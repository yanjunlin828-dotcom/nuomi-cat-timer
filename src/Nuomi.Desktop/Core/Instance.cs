namespace Nuomi;

// A process-held OS file share lock disappears on exit, even on an unclean shutdown.
// A second launch asks the UI thread to restore the pet without a network listener.
internal sealed class Instance : IDisposable
{
    readonly FileStream gate;
    readonly string signal;
    public bool Owner => gate != null;
    public Instance(string directory)
    {
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "instance.lock");
        signal = Path.Combine(directory, "show.request");
        try
        {
            gate = new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
        }
        catch (IOException) when (File.Exists(path)) { File.WriteAllText(signal, "show"); }
    }
    public bool Consume()
    {
        if (!File.Exists(signal))
            return false;
        try
        {
            File.Delete(signal);
            return true;
        }
        catch (IOException) { return false; }
    }
    public void Dispose() => gate?.Dispose();
}
