using System.Threading.Channels;
using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Core.Protocol;
using Ukb.Core.Sessions;
using Xunit;
using Microsoft.Extensions.Time.Testing;

public sealed class CodecTests
{
    [Theory] [InlineData(0f)] [InlineData(1.25f)] [InlineData(-300.5f)] public void BigEndianRoundTrip(float value)=>Assert.Equal(value,BigEndianCodec.ReadSingle(BigEndianCodec.WriteSingle(value)));
    [Fact] public void AllStatusValuesMatchBits(){for(int value=0;value<256;value++){StatusBits b=StatusBits.Parse((byte)value);Assert.Equal((value&1)!=0,b.LaunchDetected);Assert.Equal((value&128)!=0,b.MainParachuteCommand);}}
    [Fact] public void ScenarioFrameHasOriginalShapeAndChecksum(){byte[] frame=UkbFrameCodec.EncodeScenario(new(1,2,3,4,5,6,7,8,9));Assert.Equal(36,frame.Length);Assert.Equal(0xAB,frame[0]);Assert.Equal(unchecked((byte)frame.AsSpan(0,33).ToArray().Sum(x=>x)),frame[33]);Assert.Equal([0x0D,0x0A],frame[^2..]);}
    [Fact] public void FramerResynchronizesFragmentsAndNoise(){byte[] pyro=[0xDD,0,100,0,200,0,10,0,20,0x0D,0x0A];UkbStreamFramer f=new(true,false);Assert.Empty(f.Append([9,8,0xDD,0]));var frames=f.Append(pyro.AsSpan(2));Assert.Single(frames);Assert.Equal(UkbFrameKind.Pyro,frames[0].Kind);}
    [Fact] public void FramerReturnsConcatenatedFrames(){byte[] emergency=[0xEE,1,0x0D,0x0A];UkbStreamFramer f=new(true,false);Assert.Equal(2,f.Append(emergency.Concat(emergency).ToArray()).Count);}
    [Fact] public void CommandBytesMatchRecoveredProtocol(){Assert.Equal([0xAA,0x20,0xCA,0x0D,0x0A],UkbCommands.StartSit.ToArray());Assert.Equal([0xAA,0x24,0xCE,0x0D,0x0A],UkbCommands.SecondaryTest.ToArray());}
    [Fact] public void BigEndianUsesNetworkByteOrder(){Assert.Equal([0x3F,0x80,0x00,0x00],BigEndianCodec.WriteSingle(1f));}
    [Fact] public void StatusParsesEveryNamedBit(){StatusBits bits=StatusBits.Parse(0xFF);Assert.True(bits.LaunchDetected);Assert.True(bits.MainParachuteCommand);}
    [Fact] public void FramerRejectsMalformedTerminator(){UkbStreamFramer f=new(true,false);Assert.Empty(f.Append([0xEE,1,0,0]));}
}

public sealed class SessionTests
{
    [Fact] public async Task SitCancellationIsTerminalAndClosesTransport(){FakeTransport t=new([]);SitSession s=new(t,new(-1,1,-1,1,-1,1,-1,1));using CancellationTokenSource c=new();c.Cancel();await s.RunAsync("fake",c.Token);Assert.Equal(SessionState.Cancelled,s.State);Assert.True(t.Closed);}
    [Fact] public async Task SutCapturesOnlyFirstRisingEventAndSeparationAltitude(){byte[] status=[0xAA,1,0,0xAB,0x0D,0x0A];byte[] pyro=[0xDD,0,101,0,0,0,0,0,0,0x0D,0x0A];FakeTransport t=new([status.Concat(status).Concat(pyro).ToArray()]);SutSession s=new(t);await s.RunAsync("fake",[new(0,50,0,0,0,0,0,0,0)],"0",0,TimeSpan.Zero,TestContext.Current.CancellationToken);SutSnapshot snap=s.Snapshot();Assert.Single(snap.ProgramEvents);Assert.Equal(50,snap.FirstSeparation?.Altitude);}
    [Fact] public async Task SutHundredMillisecondProgressionUsesInjectedTime(){FakeTimeProvider time=new();FakeTransport t=new([]);SutSession s=new(t,time);Task run=s.RunAsync("fake",[new(0,1,0,0,0,0,0,0,0),new(0,2,0,0,0,0,0,0,0)],"0",0,TimeSpan.FromMilliseconds(100),TestContext.Current.CancellationToken);while(t.Writes.Count<2)await Task.Yield();Assert.False(run.IsCompleted);time.Advance(TimeSpan.FromMilliseconds(100));while(t.Writes.Count<3)await Task.Yield();time.Advance(TimeSpan.FromMilliseconds(100));await run;Assert.Equal(4,t.Writes.Count);Assert.Equal(UkbCommands.SecondaryTest.ToArray(),t.Writes[^1]);}
    [Fact] public void ResultFactoryMapsProgramsSeparationsAndLegacyCollections(){SutSnapshot snap=new([new(){Type=1,Time="100",Value=1}],[new(2,"10",0,"Yok")],[new(1,5,50)],new(10,6,40),new(11,7,30));SutResult r=ResultFactory.CreateSut(snap,new(){TeamNo="7"});Assert.Equal("7",r.TeamNo);Assert.Equal(5,r.Prog1Zaman);Assert.Equal(40,r.Prog10Irtifa);Assert.Equal(7,r.Prog11Zaman);Assert.Single(r.DETAILS);Assert.Single(r.DETAILS2);}
}

file sealed class FakeTransport(IEnumerable<ReadOnlyMemory<byte>> chunks):ISerialTransport
{
    public bool IsOpen{get;private set;} public bool Closed{get;private set;} public List<byte[]> Writes{get;}=[];
    public ValueTask OpenAsync(string p,int b,CancellationToken c){c.ThrowIfCancellationRequested();IsOpen=true;return ValueTask.CompletedTask;}
    public ValueTask WriteAsync(ReadOnlyMemory<byte>d,CancellationToken c){Writes.Add(d.ToArray());return ValueTask.CompletedTask;}
    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAllAsync([System.Runtime.CompilerServices.EnumeratorCancellation]CancellationToken c){foreach(var x in chunks){while(Writes.Count<2){c.ThrowIfCancellationRequested();await Task.Yield();}yield return x;}await Task.CompletedTask;}
    public ValueTask CloseAsync(CancellationToken c){IsOpen=false;Closed=true;return ValueTask.CompletedTask;}public ValueTask DisposeAsync()=>ValueTask.CompletedTask;
}
