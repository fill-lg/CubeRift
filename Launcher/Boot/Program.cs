using CubeRift.Launcher;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

Runtime? app = null;
try
{
    app = Runtime.AtBoot(args);
    var trust = Trust.Embedded();
    var updates = app.Client(trust);
    using var instance = Instance(app);
    if (instance == null) { app.Log("Лаунчер уже открыт."); return 0; }
    var builtIn = new Install(Path.Combine(app.DefaultClient,"app"),
        trust.Read(Path.Combine(app.DefaultClient,"receipt.rift"),"launcher",app.Platform));
    bool preferBuiltIn = false;
    for (int attempt=0;attempt<5;attempt++)
    {
        Install client = builtIn;
        bool trial = false;
        if (!preferBuiltIn)
        {
            try
            {
                var installed = updates.Installed();
                if (installed != null && installed.Info.Revision >= builtIn.Info.Revision)
                {
                    client = installed;
                    trial = updates.Read().Trial;
                }
            }
            catch(Exception ex) when (ex is IOException or InvalidDataException or System.Text.Json.JsonException)
            { app.Log("Повреждена запись обновления. Загрузка встроенного клиента. "+ex.Message); }
        }
        try
        {
            await Files.Verify(client.Directory, client.Info, null,CancellationToken.None,true);
            string ticket=Guid.NewGuid().ToString("N");
            string ready=Path.Combine(app.Data,ticket+".ready");
            var arguments = new List<string>{"--bundle",app.Bundle,"--neighbor",app.Neighbor,
                "--ticket",ticket, "--revision",client.Info.Revision.ToString(), "--version",client.Info.Version};
            if (app.Isolated)
            {
                arguments.AddRange(["--isolated",app.Data]);
            }
            app.Log($"Запуск лаунчера {client.Info.Label}, новая версия={trial}");
            using var child=Runtime.Spawn(client.Entry,arguments.ToArray());
            var startup=Stopwatch.StartNew();
            while (!File.Exists(ready) && !child.HasExited && startup.Elapsed < TimeSpan.FromSeconds(45))
                await Task.Delay(150);
            if (!File.Exists(ready))
            {
                if (!child.HasExited)
                {
                    // Only the child created above can be stopped here, never the game or another process.
                    if (trial) { child.Kill(); await child.WaitForExitAsync(); }
                    else { await child.WaitForExitAsync(); return child.ExitCode; }
                }
                throw new IOException("Окно обновлённого лаунчера не открылось.");
            }
            File.Delete(ready);
            if (trial) updates.Confirm(client.Info.Sha256);
            await child.WaitForExitAsync();
            if (child.ExitCode != Runtime.Restart) return child.ExitCode;
            preferBuiltIn = false;
        }
        catch (Exception ex) when (client != builtIn)
        {
            app.Log("Откат клиента. "+ex.Message);
            try
            {
                var previous=await updates.Rollback(trial,CancellationToken.None);
                preferBuiltIn=previous==null;
            }
            catch(Exception fail) { app.Log(fail.Message); preferBuiltIn=true; }
        }
    }
    throw new IOException("Не удалось запустить лаунчер после восстановления.");
}
catch (Exception ex)
{
    app?.Log("Ошибка запуска. "+ex);
    string message="Не удалось открыть лаунчер. "+ex.Message+(app==null?"":"\nЖурнал — "+app.LogPath);
    Console.Error.WriteLine(message);
    if (app?.Isolated != true)
    {
        if (OperatingSystem.IsWindows()) Alert.MessageBox(IntPtr.Zero,message,"Cube Rift",0x10);
        else if (OperatingSystem.IsMacOS())
            Runtime.Spawn("/usr/bin/osascript","-e","on run argv","-e",
                "display alert \"Cube Rift\" message (item 1 of argv) as critical","-e","end run",message);
    }
    return 1;
}

static FileStream? Instance(Runtime app)
{
    try { return new FileStream(Path.Combine(app.Data,"window.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None); }
    catch(IOException) { return null; }
}

internal static class Alert
{
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]
    internal static extern int MessageBox(IntPtr window,string text,string caption,uint type);
}
