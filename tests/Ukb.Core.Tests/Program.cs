using OfficeOpenXml;
using Ukb.Core.Models;
using Ukb.Core.Platform;
using Ukb.Core.Protocol;
using Ukb.Core.Sessions;
using Ukb.Infrastructure.Storage;

int passed = 0;
void Equal<T>(T expected, T actual, string name)
{
    if (!EqualityComparer<T>.Default.Equals(expected, actual)) throw new InvalidOperationException($"{name}: expected {expected}, got {actual}");
    passed++;
}

Equal("AA20CA0D0A", Convert.ToHexString(UkbCommands.StartSit), "SIT command");
Equal("AA22CC0D0A", Convert.ToHexString(UkbCommands.StartSut), "SUT command");
Equal("DA04070D0A", Convert.ToHexString(UkbCommands.Resistance("2.2", 7)), "resistance command");
for (int value = 0; value <= byte.MaxValue; value++)
{
    StatusBits bits = StatusBits.Parse((byte)value);
    Equal((value & 1) != 0, bits.LaunchDetected, $"status {value}: bit 0");
    Equal((value & 128) != 0, bits.MainParachuteCommand, $"status {value}: bit 7");
}
foreach (float value in new[] { 0f, 1f, -1f, 1234.5f, float.MaxValue })
    Equal(value, BigEndianCodec.ReadSingle(BigEndianCodec.WriteSingle(value)), $"float {value}");

ScenarioSample source = new(1, 123.5, 900.25, 1, 2, 3, 4, 5, 6);
byte[] encoded = UkbFrameCodec.EncodeScenario(source);
Equal(36, encoded.Length, "scenario frame length"); Equal((byte)0xAB, encoded[0], "scenario header");
Equal((byte)0x0D, encoded[34], "scenario CR"); Equal((byte)0x0A, encoded[35], "scenario LF");
TelemetrySample decoded = UkbFrameCodec.ParseSitTelemetry(encoded, 100);
Equal((double)(float)source.Altitude, decoded.Altitude, "scenario altitude round trip");
Equal((double)(float)source.AccelerationZ, decoded.AccelerationZ, "scenario acceleration round trip");

byte[] pyroFrame = [0xDD, 0x01, 0x2C, 0x00, 0x96, 0x03, 0xE8, 0x01, 0xF4, 0x0D, 0x0A];
PyroMeasurements pyro = UkbFrameCodec.ParsePyro(pyroFrame);
Equal(3d, pyro.Pyro1Voltage, "pyro voltage 1"); Equal(1.5d, pyro.Pyro2Voltage, "pyro voltage 2");
Equal(1d, pyro.Pyro1Current, "pyro current 1"); Equal(.5d, pyro.Pyro2Current, "pyro current 2");

UkbStreamFramer sitFramer = new(true, false);
Equal(0, sitFramer.Append([0x99, 0xDD, 0x01]).Count, "fragment withheld");
IReadOnlyList<UkbFrame> fragmented = sitFramer.Append(pyroFrame.AsSpan(2));
Equal(1, fragmented.Count, "fragment assembled"); Equal(UkbFrameKind.Pyro, fragmented[0].Kind, "fragment kind");
UkbStreamFramer sutFramer = new(false, true);
IReadOnlyList<UkbFrame> combined = sutFramer.Append([.. pyroFrame, 0xAA, 0x81, 0, 0x2B, 0x0D, 0x0A]);
Equal(2, combined.Count, "combined frames"); Equal(UkbFrameKind.SutStatus, combined[1].Kind, "status kind");
Equal(0, sutFramer.Append([0xDD, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2]).Count, "malformed rejected");

FakeTransport sitTransport = new(new ReadOnlyMemory<byte>[] { encoded.AsMemory(0, 9), encoded.AsMemory(9), pyroFrame });
SitSession sit = new(sitTransport, new(-1000, 1000, 0, 2000, -100, 100, -180, 180));
await sit.RunAsync("fake", CancellationToken.None);
Equal(SessionState.Running, sit.State, "SIT stream ended while running");
SitSnapshot sitSnapshot = sit.Snapshot();
Equal(1, sitSnapshot.Telemetry.Count, "SIT telemetry count"); Equal(8, sitSnapshot.Details.Count, "SIT detail count");
Equal(2, sitSnapshot.Measurements.Count, "SIT pyro count"); Equal(true, sitTransport.Closed, "SIT cleanup");

FakeTransport emergencyTransport = new(new ReadOnlyMemory<byte>[] { new byte[] { 0xEE, 0x03, 0x0D, 0x0A } });
SitSession emergency = new(emergencyTransport, new(-1, 1, -1, 1, -1, 1, -1, 1));
await emergency.RunAsync("fake", CancellationToken.None);
Equal(SessionState.Faulted, emergency.State, "emergency state"); Equal((byte?)3, emergency.Error?.DeviceCode, "emergency code");

FakeTransport sutTransport = new(new ReadOnlyMemory<byte>[] { new byte[] { 0xAA, 0x81, 0, 0x2B, 0x0D, 0x0A }, pyroFrame });
SutSession sut = new(sutTransport);
await sut.RunAsync("fake", [source], "0", 0, TimeSpan.Zero, CancellationToken.None);
Equal(SessionState.Completed, sut.State, "SUT completed");
SutSnapshot sutSnapshot = sut.Snapshot();
Equal(2, sutSnapshot.ProgramEvents.Count, "SUT rising program events"); Equal(4, sutSnapshot.PyroDetails.Count, "SUT pyro details");
Equal(true, sutSnapshot.FirstSeparation is not null, "first separation"); Equal(true, sutSnapshot.SecondSeparation is not null, "second separation");
Equal("AA22CC0D0A", Convert.ToHexString(sutTransport.Writes[0]), "SUT initializes");
Equal(36, sutTransport.Writes[1].Length, "SUT sends scenario"); Equal("AA24CE0D0A", Convert.ToHexString(sutTransport.Writes[2]), "SUT stops");

string tempRoot = Path.Combine(Path.GetTempPath(), "ukb-tests-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(tempRoot);
try
{
    TestPaths paths = new(tempRoot); JsonResultRepository repository = new(paths);
    TeamResult result = new() { TeamNo = "42", TeamName = "Team", CategoryName = "A", DETAILS = [new(1.2, "10", 0, "Yok")] };
    string saved = await repository.SaveSitAsync(result, new DateTime(2026, 1, 2, 3, 4, 5), CancellationToken.None);
    Equal("42_20260102_030405_SIT.json", Path.GetFileName(saved), "SIT filename");
    Equal((byte)'[', (await File.ReadAllBytesAsync(saved))[0], "JSON no BOM");
    TeamResult? loaded = await JsonResultRepository.LoadFirstAsync<TeamResult>(saved, CancellationToken.None);
    Equal("Team", loaded?.TeamName, "JSON round trip"); Equal(1, repository.List().Count, "result discovery");
    repository.Delete(saved); Equal(0, repository.List().Count, "result deletion");
    ResultWorkbookExporter exporter = new(); byte[] workbook = exporter.ExportSit(result);
    using ExcelPackage package = new(new MemoryStream(workbook));
    Equal("SIT Veriler", package.Workbook.Worksheets[0].Name, "SIT worksheet 1");
    Equal("SIT Pyro Verileri", package.Workbook.Worksheets[1].Name, "SIT worksheet 2");
    Equal("Zaman", package.Workbook.Worksheets[0].Cells[1, 1].Text, "SIT workbook header");
}
finally { Directory.Delete(tempRoot, recursive: true); }

Console.WriteLine($"Ukb software-verifiable tests: {passed}/{passed} PASS");

file sealed class FakeTransport(IEnumerable<ReadOnlyMemory<byte>> reads) : ISerialTransport
{
    private readonly IReadOnlyList<ReadOnlyMemory<byte>> _reads = reads.ToArray();
    public List<byte[]> Writes { get; } = [];
    public bool IsOpen { get; private set; }
    public bool Closed { get; private set; }
    public ValueTask OpenAsync(string portName, int baudRate, CancellationToken cancellationToken) { IsOpen = true; return ValueTask.CompletedTask; }
    public ValueTask WriteAsync(ReadOnlyMemory<byte> data, CancellationToken cancellationToken) { Writes.Add(data.ToArray()); return ValueTask.CompletedTask; }
    public async IAsyncEnumerable<ReadOnlyMemory<byte>> ReadAllAsync([System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    { foreach (ReadOnlyMemory<byte> value in _reads) { cancellationToken.ThrowIfCancellationRequested(); yield return value; await Task.Yield(); } }
    public ValueTask CloseAsync(CancellationToken cancellationToken) { IsOpen = false; Closed = true; return ValueTask.CompletedTask; }
    public ValueTask DisposeAsync() => CloseAsync(CancellationToken.None);
}

file sealed class TestPaths(string root) : IAppPaths
{
    public string ConfigurationDirectory { get; } = Path.Combine(root, "config");
    public string DataDirectory { get; } = Path.Combine(root, "data");
    public string CacheDirectory { get; } = Path.Combine(root, "cache");
    public string TemporaryDirectory { get; } = Path.Combine(root, "temp");
    public string TestRunsDirectory { get; } = Path.Combine(root, "data", "Test");
    public void EnsureCreated() { }
}
