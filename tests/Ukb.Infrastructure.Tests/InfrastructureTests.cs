using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Infrastructure.Storage;
using Xunit;

public sealed class InfrastructureTests : IDisposable
{
    private readonly string _root=Path.Combine(Path.GetTempPath(),"ukb-tests-"+Guid.NewGuid().ToString("N"));
    private readonly TestPaths _paths;
    public InfrastructureTests(){_paths=new(_root);_paths.EnsureCreated();}

    [Fact] public async Task SettingsRoundTrip(){TextSettingsStore store=new(_paths);await store.WriteSelectedPortAsync("COM7",TestContext.Current.CancellationToken);Assert.Equal("COM7",await store.ReadSelectedPortAsync(TestContext.Current.CancellationToken));}
    [Fact] public async Task LimitsPreserveEightLineOrder(){ExtendedSettingsStore store=new(_paths);await store.WriteLimitsAsync(Enumerable.Range(1,8).Select(x=>(double)x),TestContext.Current.CancellationToken);Assert.Equal(Enumerable.Range(1,8).Select(x=>(double)x),await store.ReadLimitsAsync(TestContext.Current.CancellationToken));}
    [Fact] public async Task TeamsUseLegacyPropertyNames(){TeamRepository repository=new(_paths);await repository.SaveAsync([new(){TeamNo="1",TeamName="A",CategoryName="B"}],TestContext.Current.CancellationToken);Assert.Equal("1",Assert.Single(await repository.LoadAsync(TestContext.Current.CancellationToken)).TeamNo);Assert.Contains("\"TeamNo\"",File.ReadAllText(Path.Combine(_paths.DataDirectory,"teamList.json")));}
    [Fact] public async Task ResultsSaveDiscoverLoadDelete(){JsonResultRepository repository=new(_paths);string path=await repository.SaveSitAsync(new(){TeamNo="42"},new(2026,1,2,3,4,5),TestContext.Current.CancellationToken);Assert.Equal("SIT",Assert.Single(repository.List()).Kind);Assert.Equal("42",(await JsonResultRepository.LoadFirstAsync<TeamResult>(path,TestContext.Current.CancellationToken))?.TeamNo);repository.Delete(path);Assert.Empty(repository.List());}
    [Fact] public void TeamWorkbookReadsThreeColumnsAndSkipsMalformed(){string path=Path.Combine(_root,"teams.xlsx");WriteWorkbook(path,[["No","Name","Category"],["7","Team","Rocket"],["8","",""]]);TeamWorkbookImport import=new TeamWorkbookImporter().Read(path);Assert.Single(import.Teams);Assert.Equal([3],import.SkippedRows);}
    [Fact] public void LegacyImportNeverMutatesSource(){string source=Path.Combine(_root,"legacy");Directory.CreateDirectory(Path.Combine(source,"Test"));File.WriteAllText(Path.Combine(source,"settings.txt"),"COM1");File.WriteAllText(Path.Combine(source,"Test","a_SIT.json"),"[]");LegacyImportReport report=new LegacyDataImporter(_paths).Import(source);Assert.Equal(1,report.Settings);Assert.Equal(1,report.Results);Assert.True(File.Exists(Path.Combine(source,"settings.txt")));}
    [Fact] public void ResultDeleteRejectsPathsOutsideDataDirectory(){Assert.Throws<InvalidOperationException>(()=>new JsonResultRepository(_paths).Delete(Path.Combine(_root,"outside.json")));}
    [Fact] public void ResultFilterIsCaseInsensitive(){File.WriteAllText(Path.Combine(_paths.TestRunsDirectory,"ALPHA_SIT.json"),"[]");Assert.Single(new JsonResultRepository(_paths).List("alpha"));}
    [Fact] public void SitWorkbookContainsExpectedSheets(){byte[] bytes=new ResultWorkbookExporter().ExportSit(new(){UKBList=[new(1,"1",0,"Yok")]});Assert.Equal(["SIT Veriler","SIT Pyro Verileri"],SheetNames(bytes));}
    [Fact] public void SutWorkbookContainsExpectedSheets(){Assert.Equal(["SUT Veriler","SUT Pyro Verileri",".","Hata Mesajı"],SheetNames(new ResultWorkbookExporter().ExportSut(new())));}
    [Fact] public void ArchiveWithoutWorkbookIsRejected(){string archive=Path.Combine(_root,"empty.zip");using(var zip=System.IO.Compression.ZipFile.Open(archive,System.IO.Compression.ZipArchiveMode.Create))zip.CreateEntry("readme.txt");Assert.Throws<InvalidDataException>(()=>new ScenarioArchiveReader().ExtractWorkbook(archive,Path.Combine(_root,"out"),""));}
    [Fact] public async Task SettingsCreatesConfigurationDirectory(){Directory.Delete(_paths.ConfigurationDirectory,true);await new TextSettingsStore(_paths).WriteSelectedPortAsync("tty.test",TestContext.Current.CancellationToken);Assert.True(File.Exists(Path.Combine(_paths.ConfigurationDirectory,"settings.txt")));}

    public void Dispose(){if(Directory.Exists(_root))Directory.Delete(_root,true);}
    private static string[] SheetNames(byte[] bytes){using MemoryStream stream=new(bytes);using SpreadsheetDocument document=SpreadsheetDocument.Open(stream,false);Workbook workbook=document.WorkbookPart?.Workbook??throw new InvalidDataException();return workbook.Sheets!.Elements<Sheet>().Select(x=>x.Name?.Value??string.Empty).ToArray();}
    private static void WriteWorkbook(string path,string[][] rows){using SpreadsheetDocument document=SpreadsheetDocument.Create(path,SpreadsheetDocumentType.Workbook);WorkbookPart workbook=document.AddWorkbookPart();workbook.Workbook=new Workbook();WorksheetPart worksheet=workbook.AddNewPart<WorksheetPart>();SheetData data=new();worksheet.Worksheet=new Worksheet(data);foreach(string[] values in rows){Row row=new();foreach(string value in values)row.Append(new Cell{DataType=CellValues.InlineString,InlineString=new InlineString(new Text(value))});data.Append(row);}workbook.Workbook.Append(new Sheets(new Sheet{Id=workbook.GetIdOfPart(worksheet),SheetId=1,Name="Teams"}));workbook.Workbook.Save();}
}

sealed class TestPaths(string root):IAppPaths
{
    public string ConfigurationDirectory=>Path.Combine(root,"config");public string DataDirectory=>Path.Combine(root,"data");public string CacheDirectory=>Path.Combine(root,"cache");public string TemporaryDirectory=>Path.Combine(root,"tmp");public string TestRunsDirectory=>Path.Combine(root,"data","Test");
    public void EnsureCreated(){Directory.CreateDirectory(ConfigurationDirectory);Directory.CreateDirectory(DataDirectory);Directory.CreateDirectory(CacheDirectory);Directory.CreateDirectory(TemporaryDirectory);Directory.CreateDirectory(TestRunsDirectory);}
}
