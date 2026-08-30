using Ukb.Core.Models;
using Ukb.Core.Protocol;
using Xunit;

public sealed class FirmwareProtocolParityTests
{
    [Fact] public void SerialConfigurationMatchesFirmware(){Assert.Equal(115200,UkbProtocol.SerialBaudRate);Assert.Equal(8,UkbProtocol.DataBits);Assert.Equal(100,UkbProtocol.SutCadenceMilliseconds);}
    [Fact] public void FirmwareModeCommandsAreExactGoldenVectors(){Assert.Equal([0xAA,0x20,0xCA,0x0D,0x0A],UkbCommands.StartSit.ToArray());Assert.Equal([0xAA,0x22,0xCC,0x0D,0x0A],UkbCommands.StartSut.ToArray());Assert.Equal([0xAA,0x24,0xCE,0x0D,0x0A],UkbCommands.SecondaryTest.ToArray());}
    [Theory][InlineData(1f,0x3F,0x80,0x00,0x00)][InlineData(-1f,0xBF,0x80,0x00,0x00)][InlineData(0f,0x00,0x00,0x00,0x00)][InlineData(123.456f,0x42,0xF6,0xE9,0x79)]
    public void FirmwareBigEndianFloatVectors(float value,byte a,byte b,byte c,byte d)=>Assert.Equal([a,b,c,d],BigEndianCodec.WriteSingle(value));
    [Fact] public void SutInputPacketMatchesFirmwareGoldenVector(){byte[] expected=[0xAB,0x3F,0x80,0x00,0x00,0xBF,0x80,0x00,0x00,0x00,0x00,0x00,0x00,0x42,0xF6,0xE9,0x79,0x40,0x20,0x00,0x00,0xC0,0x20,0x00,0x00,0x43,0xC8,0x00,0x00,0x44,0x16,0x00,0x00,0xE8,0x0D,0x0A];Assert.Equal(expected,UkbFrameCodec.EncodeScenario(new(0,1,-1,-2.5,400,600,0,123.456,2.5)));}
    [Fact] public void FirmwareStatusPacketIsAccepted(){byte[] packet=[0xAA,0x81,0x00,0x2B,0x0D,0x0A];UkbFrame frame=Assert.Single(new UkbStreamFramer(false,true).Append(packet));Assert.Equal(UkbFrameKind.SutStatus,frame.Kind);}
    [Fact] public void BadFirmwareStatusChecksumIsRejected(){Assert.Empty(new UkbStreamFramer(false,true).Append([0xAA,0x81,0x00,0x00,0x0D,0x0A]));}
    [Fact] public void BadTelemetryChecksumIsRejected(){byte[] packet=[0xAB,..new byte[32],0x00,0x0D,0x0A];Assert.Empty(new UkbStreamFramer(true,false).Append(packet));}
    [Fact] public void StatusMasksMatchFirmwarePacking(){StatusBits bits=StatusBits.Parse(0xFF);Assert.True(bits.LaunchDetected);Assert.True(bits.BurnoutElapsed);Assert.True(bits.MinimumAltitudeExceeded);Assert.True(bits.AttitudeLimitExceeded);Assert.True(bits.DescentStarted);Assert.True(bits.DrogueCommand);Assert.True(bits.MainAltitudeCrossed);Assert.True(bits.MainParachuteCommand);}
    [Fact] public void ResistanceVectorMatchesOriginalDesktopRevision(){Assert.Equal([0xDA,0x05,0x07,0x0D,0x0A],UkbCommands.Resistance("1",7));}
    [Fact] public void FirmwareSimulatorRunsSitSutAndStopModes(){FirmwareSimulator device=new();device.Receive(UkbCommands.StartSit);Assert.Equal(36,device.Tick().Length);device.Receive(UkbCommands.StartSut);device.Receive(UkbFrameCodec.EncodeScenario(new(0,450,1000,0,0,0,0,0,3)));byte[] status=device.Tick();Assert.Equal([0xAA,0x05,0x00,0xAF,0x0D,0x0A],status);device.Receive(UkbCommands.SecondaryTest);Assert.Empty(device.Tick());}
}

file sealed class FirmwareSimulator
{
    private int _mode;private ScenarioSample _sample=new(0,0,0,0,0,0,0,0,0);
    public void Receive(ReadOnlySpan<byte> bytes){if(bytes.Length>=2&&bytes[0]==0xAA){_mode=bytes[1] switch{0x20=>1,0x22=>2,0x24=>0,_=>_mode};return;}if(_mode==2&&bytes.Length==36&&bytes[0]==0xAB)_sample=new(0,BigEndianCodec.ReadSingle(bytes[1..5]),BigEndianCodec.ReadSingle(bytes[5..9]),BigEndianCodec.ReadSingle(bytes[21..25]),BigEndianCodec.ReadSingle(bytes[25..29]),BigEndianCodec.ReadSingle(bytes[29..33]),BigEndianCodec.ReadSingle(bytes[9..13]),BigEndianCodec.ReadSingle(bytes[13..17]),BigEndianCodec.ReadSingle(bytes[17..21]));}
    public byte[] Tick(){if(_mode==0)return[];if(_mode==1)return UkbFrameCodec.EncodeScenario(new(0,0,1013.25,0,0,0,0,0,1));byte status=0;if(_sample.AccelerationZ>2.5)status|=1;if(_sample.Altitude>400)status|=4;byte[] packet=[0xAA,status,0,0,0x0D,0x0A];packet[3]=UkbProtocol.AdditiveChecksum(packet.AsSpan(0,3));return packet;}
}
