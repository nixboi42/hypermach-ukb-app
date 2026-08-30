using System.Globalization;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Ukb.Core.Models;

namespace Ukb.Infrastructure.Storage;

public sealed record ScenarioWorkbook(IReadOnlyList<ScenarioSample> Samples, double Apogee1, double Apogee2,
    double Main1, double Main2, IReadOnlyList<(double Start, double End)> ProgramWindows);

public sealed class ScenarioWorkbookService
{
    public ScenarioWorkbook Read(string path)
    {
        using SpreadsheetDocument document = SpreadsheetDocument.Open(path, false);
        WorksheetPart sheet = WorkbookIo.FirstWorksheet(document);
        List<ScenarioSample> samples = [];
        for (uint row = 2; ; row++)
        {
            if (string.IsNullOrWhiteSpace(WorkbookIo.Text(document, sheet, row, 1))) break;
            samples.Add(new(WorkbookIo.Number(document,sheet,row,1),WorkbookIo.Number(document,sheet,row,2),
                WorkbookIo.Number(document,sheet,row,3),WorkbookIo.Number(document,sheet,row,4),
                WorkbookIo.Number(document,sheet,row,5),WorkbookIo.Number(document,sheet,row,6),
                WorkbookIo.Number(document,sheet,row,7),WorkbookIo.Number(document,sheet,row,8),WorkbookIo.Number(document,sheet,row,9)));
        }
        List<(double Start,double End)> windows=[];
        for(uint column=12;column<=19;column++) windows.Add((WorkbookIo.Number(document,sheet,2,column)*10,WorkbookIo.Number(document,sheet,3,column)*10));
        return new(samples,WorkbookIo.Number(document,sheet,2,10)*10,WorkbookIo.Number(document,sheet,3,10)*10,
            WorkbookIo.Number(document,sheet,2,11)*10,WorkbookIo.Number(document,sheet,3,11)*10,windows);
    }
}

public sealed class ResultWorkbookExporter
{
    public byte[] ExportSit(TeamResult result) => WorkbookIo.Create(builder =>
    {
        WorksheetPart details=builder.Add("SIT Veriler");
        builder.Row(details,["Zaman","İrtifa","Basınç","Açı X","Açı Y","Açı Z","İvme X","İvme Y","İvme Z","Basınç Referans","Irtifa Referans"]);
        bool first=true;
        foreach(IGrouping<string,PyroSample> group in result.UKBList.GroupBy(static value=>value.Time))
        { List<object?> values=[group.Key]; for(int type=0;type<8;type++) values.Add(group.FirstOrDefault(value=>value.Type==type)?.Value??0d); values.Add(first?result.BasincReferans:null);values.Add(first?result.IrtifaReferans:null);first=false;builder.Row(details,values); }
        WorksheetPart pyro=builder.Add("SIT Pyro Verileri");builder.Row(pyro,["Zaman","Pyro 1 (V)","Pyro 2 (V)"]);
        foreach(IGrouping<string,PyroSample> group in result.DETAILS.GroupBy(static value=>value.Time)) builder.Row(pyro,[group.Key,group.FirstOrDefault(value=>value.Type==0)?.Value??0d,group.FirstOrDefault(value=>value.Type==1)?.Value??0d]);
    });

    public byte[] ExportSut(SutResult result) => WorkbookIo.Create(builder =>
    {
        WorksheetPart details=builder.Add("SUT Veriler");builder.Row(details,["Zaman","Kalkış","Burnout","İrtifa Eşiği","Açı","Alçalma","Sürüklenme Paraşütü","Belirli İrtifa","Ana Paraşüt"]);
        HashSet<int> found=[];
        foreach(SutDetail value in result.DETAILS){if(value.Value!=1||!found.Add(value.Type))continue;List<object?> row=[value.Time];for(int type=1;type<=8;type++)row.Add(value.Type==type?1:0);builder.Row(details,row);}
        WorksheetPart pyro=builder.Add("SUT Pyro Verileri");builder.Row(pyro,["Zaman","Pyro 1 (V)","Pyro 2 (V)","Akım 1 (A)","Akım 2 (A)"]);
        for(int index=0;index+1<result.DETAILS2.Count;index+=2){IReadOnlyList<PyroSample> group=result.DETAILS2.Skip(index).Take(2).ToArray();List<object?> row=[group[0].Time];for(int type=0;type<4;type++)row.Add(group.FirstOrDefault(value=>value.Type==type)?.Value??0d);builder.Row(pyro,row);}
        WorksheetPart events=builder.Add(".");builder.Row(events,["Prog1 Zaman","Prog1 Irtifa","Prog2 Zaman","Prog2 Irtifa","Prog3 Zaman","Prog3 Irtifa","Prog4 Zaman","Prog4 Irtifa","Prog5 Zaman","Prog5 Irtifa","Prog6 Zaman","Prog6 Irtifa","Prog7 Zaman","Prog7 Irtifa","Prog8 Zaman","Prog8 Irtifa","Prog10 Zaman","Prog10 Irtifa","Prog11 Zaman","Prog11 Irtifa"]);
        double[] times=[result.Prog1Zaman,result.Prog2Zaman,result.Prog3Zaman,result.Prog4Zaman,result.Prog5Zaman,result.Prog6Zaman,result.Prog7Zaman,result.Prog8Zaman,result.Prog10Zaman,result.Prog11Zaman];double[] altitudes=[result.Prog1Irtifa,result.Prog2Irtifa,result.Prog3Irtifa,result.Prog4Irtifa,result.Prog5Irtifa,result.Prog6Irtifa,result.Prog7Irtifa,result.Prog8Irtifa,result.Prog10Irtifa,result.Prog11Irtifa];
        List<object?> eventRow=[];for(int index=0;index<times.Length;index++){eventRow.Add(times[index]);eventRow.Add(altitudes[index]);}builder.Row(events,eventRow);
        WorksheetPart error=builder.Add("Hata Mesajı");builder.Row(error,["Hata Mesajı"]);builder.Row(error,[result.HataMesaj]);
    });
}

public sealed record TeamWorkbookImport(IReadOnlyList<TeamModel> Teams,IReadOnlyList<int> SkippedRows);
public sealed class TeamWorkbookImporter
{
    public TeamWorkbookImport Read(string path)
    {
        using SpreadsheetDocument document=SpreadsheetDocument.Open(path,false);WorksheetPart sheet=WorkbookIo.FirstWorksheet(document);List<TeamModel> teams=[];List<int> skipped=[];
        for(uint row=2;;row++){string no=WorkbookIo.Text(document,sheet,row,1).Trim(),name=WorkbookIo.Text(document,sheet,row,2).Trim(),category=WorkbookIo.Text(document,sheet,row,3).Trim();if(no.Length==0&&name.Length==0&&category.Length==0)break;if(no.Length==0||name.Length==0||category.Length==0){skipped.Add((int)row);continue;}teams.Add(new(){TeamNo=no,TeamName=name,CategoryName=category});}
        return new(teams,skipped);
    }
}

internal static class WorkbookIo
{
    internal static WorksheetPart FirstWorksheet(SpreadsheetDocument document){WorkbookPart workbook=document.WorkbookPart??throw new InvalidDataException("Workbook is missing its workbook part.");Workbook workbookDocument=workbook.Workbook??throw new InvalidDataException("Workbook is empty.");Sheet sheet=workbookDocument.Sheets?.Elements<Sheet>().FirstOrDefault()??throw new InvalidDataException("Workbook has no first worksheet.");string relationship=sheet.Id?.Value??throw new InvalidDataException("Worksheet has no relationship.");return (WorksheetPart)workbook.GetPartById(relationship);}
    internal static string Text(SpreadsheetDocument document,WorksheetPart sheet,uint row,uint column){string reference=Column(column)+row.ToString(CultureInfo.InvariantCulture);Worksheet worksheet=sheet.Worksheet??throw new InvalidDataException("Worksheet is empty.");Cell? cell=worksheet.Descendants<Cell>().FirstOrDefault(x=>x.CellReference?.Value==reference);if(cell is null){Row? rowElement=worksheet.GetFirstChild<SheetData>()?.Elements<Row>().ElementAtOrDefault((int)row-1);cell=rowElement?.Elements<Cell>().ElementAtOrDefault((int)column-1);}if(cell is null)return string.Empty;string value=cell.InlineString?.InnerText??cell.CellValue?.InnerText??cell.InnerText;if(cell.DataType?.Value==CellValues.SharedString&&int.TryParse(value,out int index))return document.WorkbookPart?.SharedStringTablePart?.SharedStringTable?.Elements<SharedStringItem>().ElementAtOrDefault(index)?.InnerText??string.Empty;return value;}
    internal static double Number(SpreadsheetDocument document,WorksheetPart sheet,uint row,uint column)=>double.TryParse(Text(document,sheet,row,column),NumberStyles.Any,CultureInfo.InvariantCulture,out double value)?value:0d;
    internal static byte[] Create(Action<WorkbookBuilder> build){using MemoryStream stream=new();using(SpreadsheetDocument document=SpreadsheetDocument.Create(stream,SpreadsheetDocumentType.Workbook)){WorkbookBuilder builder=new(document);build(builder);builder.Save();}return stream.ToArray();}
    private static string Column(uint number){string value="";while(number>0){number--;value=(char)('A'+number%26)+value;number/=26;}return value;}
}

internal sealed class WorkbookBuilder
{
    private readonly WorkbookPart _workbook;private readonly Sheets _sheets;private uint _sheetId=1;
    internal WorkbookBuilder(SpreadsheetDocument document){_workbook=document.AddWorkbookPart();_workbook.Workbook=new Workbook();_sheets=_workbook.Workbook.AppendChild(new Sheets());}
    internal WorksheetPart Add(string name){WorksheetPart part=_workbook.AddNewPart<WorksheetPart>();part.Worksheet=new Worksheet(new SheetData());_sheets.Append(new Sheet{Id=_workbook.GetIdOfPart(part),SheetId=_sheetId++,Name=name});return part;}
    internal void Row(WorksheetPart part,IEnumerable<object?> values){Row row=new();foreach(object? value in values){Cell cell=new();if(value is null){cell.DataType=CellValues.String;cell.CellValue=new CellValue(string.Empty);}else if(value is string text){cell.DataType=CellValues.InlineString;cell.InlineString=new InlineString(new Text(text));}else{cell.DataType=CellValues.Number;cell.CellValue=new CellValue(Convert.ToString(value,CultureInfo.InvariantCulture)??string.Empty);}row.Append(cell);}Worksheet worksheet=part.Worksheet??throw new InvalidDataException("Worksheet is empty.");worksheet.GetFirstChild<SheetData>()!.Append(row);}
    internal void Save(){foreach(WorksheetPart part in _workbook.WorksheetParts)(part.Worksheet??throw new InvalidDataException("Worksheet is empty.")).Save();(_workbook.Workbook??throw new InvalidDataException("Workbook is empty.")).Save();}
}
