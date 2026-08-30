using Ukb.Core.Models;

namespace Ukb.Core.Sessions;

public static class ResultFactory
{
    public static TeamResult CreateSit(SitSnapshot snapshot,TeamModel team)=>new(){TeamNo=team.TeamNo,TeamName=team.TeamName,CategoryName=team.CategoryName,BasincReferans=team.BasincReferans,IrtifaReferans=team.IrtifaReferans,UKBList=snapshot.Details.ToList(),DETAILS=snapshot.Measurements.ToList()};
    public static SutResult CreateSut(SutSnapshot snapshot,TeamModel team,int fileNo=0,string error="")
    {
        SutResult result=new(){TeamNo=team.TeamNo,TeamName=team.TeamName,CategoryName=team.CategoryName,FileNo=fileNo,HataMesaj=error,DETAILS=snapshot.StatusDetails.ToList(),DETAILS2=snapshot.PyroDetails.ToList()};
        foreach(var e in snapshot.ProgramEvents)Set(result,e);if(snapshot.FirstSeparation is{}a)Set(result,a);if(snapshot.SecondSeparation is{}b)Set(result,b);return result;
    }
    private static void Set(SutResult r,SutProgramEvent e){switch(e.Program){case 1:r.Prog1Zaman=e.TimeIndex;r.Prog1Irtifa=e.Altitude;break;case 2:r.Prog2Zaman=e.TimeIndex;r.Prog2Irtifa=e.Altitude;break;case 3:r.Prog3Zaman=e.TimeIndex;r.Prog3Irtifa=e.Altitude;break;case 4:r.Prog4Zaman=e.TimeIndex;r.Prog4Irtifa=e.Altitude;break;case 5:r.Prog5Zaman=e.TimeIndex;r.Prog5Irtifa=e.Altitude;break;case 6:r.Prog6Zaman=e.TimeIndex;r.Prog6Irtifa=e.Altitude;break;case 7:r.Prog7Zaman=e.TimeIndex;r.Prog7Irtifa=e.Altitude;break;case 8:r.Prog8Zaman=e.TimeIndex;r.Prog8Irtifa=e.Altitude;break;case 10:r.Prog10Zaman=e.TimeIndex;r.Prog10Irtifa=e.Altitude;break;case 11:r.Prog11Zaman=e.TimeIndex;r.Prog11Irtifa=e.Altitude;break;}}
}
