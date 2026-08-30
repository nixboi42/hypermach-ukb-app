using System.Globalization;
using Avalonia;
using Avalonia.Controls;

namespace Ukb.App.Services;

public static class LocalizationService
{
    private static readonly IReadOnlyDictionary<string,(string En,string Tr)> Values=new Dictionary<string,(string,string)>
    {
        ["NavHome"]=("Dashboard","Ana Sayfa"),["NavSit"]=("SIT","SIT"),["NavSut"]=("SUT","SUT"),["NavResults"]=("Results","Sonuçlar"),["NavSettings"]=("Settings","Ayarlar"),["NavInfo"]=("Info","Bilgi"),
        ["Connect"]=("CONNECT","BAĞLAN"),["Refresh"]=("Refresh","Yenile"),["Start"]=("Start","Başlat"),["Stop"]=("Stop / Cancel","Durdur / İptal"),["LoadWorkbook"]=("Load workbook","Çalışma kitabı yükle"),
        ["Delete"]=("Delete","Sil"),["ImportJson"]=("Import JSON","JSON içe aktar"),["ExportXlsx"]=("Export XLSX","XLSX dışa aktar"),["Open"]=("Open","Aç"),
        ["SaveSettings"]=("SAVE SETTINGS","AYARLARI KAYDET"),["TeamManagement"]=("Team management","Takım yönetimi"),["CreateTeam"]=("CREATE TEAM","TAKIM OLUŞTUR"),["ImportTeams"]=("IMPORT TEAM XLSX","TAKIM XLSX İÇE AKTAR"),["ImportLegacy"]=("IMPORT ORIGINAL UKB DATA DIRECTORY","ORİJİNAL UKB VERİ KLASÖRÜNÜ İÇE AKTAR"),
        ["Yes"]=("Yes","Evet"),["No"]=("No","Hayır"),["Cancel"]=("Cancel","İptal"),["Close"]=("Close","Kapat"),["Search"]=("Search","Ara"),["SerialDevice"]=("Serial device","Seri aygıt")
    };
    public static string Get(string key,CultureInfo? culture=null){bool tr=(culture??CultureInfo.CurrentUICulture).TwoLetterISOLanguageName=="tr";return Values.TryGetValue(key,out var v)?(tr?v.Tr:v.En):key;}
    public static void Apply(IResourceDictionary resources,CultureInfo? culture=null){foreach(string key in Values.Keys)resources[key]=Get(key,culture);}
    public static IReadOnlyCollection<string> Keys=>Values.Keys.ToArray();
}
