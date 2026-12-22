using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System.Text.Json;
namespace Tochki;

public record Clip(string Text, string File, int Ms,string Speaker="xenia",string Event="school");
public sealed class Voice(string folder,bool effect=false)
{
    public Dictionary<string, Clip> Index = effect ? Directory.GetFiles(folder,"*.wav").ToDictionary(p=>Path.GetFileNameWithoutExtension(p),p=>new Clip("",Path.GetFileName(p),0)) : JsonSerializer.Deserialize<Dictionary<string, Clip>>(File.ReadAllText(Path.Combine(folder, "index.json")), JsonSerializerOptions.Web)!;
    WaveOutEvent? device;
    WaveFileReader? reader;
    Action? completion;
    public string Current = "";
    public bool Speaking => device!=null;
    public bool Paused => device?.PlaybackState == PlaybackState.Paused;
    public void Pause() { if (Paused) device?.Play(); else device?.Pause(); }
    public void Stop()
    {
        var old = device; device = null; completion = null;
        old?.Stop(); old?.Dispose(); reader?.Dispose(); reader = null;
    }
    public void Repeat(double volume) => Play(Current, volume, completion);
    public bool Play(string id, double volume, Action? finished = null)
    {
        Stop(); Current = id; completion = finished;
        if (volume > 0 && Index.TryGetValue(id, out var clip))
        {
            try
            {
                reader = new WaveFileReader(Path.Combine(folder, clip.File));
                var player = device = new WaveOutEvent { DesiredLatency = 120 };
                var samples = new VolumeSampleProvider(reader.ToSampleProvider()) { Volume = (float)volume };
                player.Init(samples.ToWaveProvider16());
                var dispatcher = System.Windows.Threading.Dispatcher.CurrentDispatcher;
                player.PlaybackStopped += (_, _) => dispatcher.InvokeAsync(() =>
                {
                    if (device != player) return;
                    var done = completion; Stop(); done?.Invoke();
                });
                player.Play(); return true;
            }
            catch { Stop(); }
        }
        completion = null; finished?.Invoke(); return volume == 0;
    }
}
