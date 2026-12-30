using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using System.Text.Json;

namespace CubeRift.Launcher;

public sealed partial class MainWindow
{
    string InstallText() => !hub.Damaged && !hub.HasCopy ? "Установить игру" :
        hub.Damaged || hub.Match ? "Восстановить файлы" : "Обновить игру";

    void Status(string title,string subtitle="",IBrush? color=null)
    {
        status.Text=title;
        detail.Text=subtitle;
        detail.IsVisible=subtitle.Length>0;
        ToolTip.SetTip(status,title);
        ToolTip.SetTip(detail,subtitle);
        led.Background=color??Mint;
    }

    void Footer()
    {
        footerButtons.Children.Clear();
        if (busy)
        {
            Status(message,hint,Gold);
            if (active!=null)
                footerButtons.Children.Add(Click("Отменить",()=>
                {
                    active?.Cancel();
                    Status("Отменяем операцию","Проверенные файлы останутся на месте.",Gold);
                    return Task.CompletedTask;
                }));
            return;
        }

        string installed=hub.Current??"нет";
        string versions=$"Установлено: {installed}     /     Доступно: {hub.Available?.Info.Label??"нет данных"}";
        if (externalGame) { Status("Игра запущена","Для обновления файлов сначала выйдите из игры.",Gold); return; }
        if (message!="") Status(message,hint==""?versions:hint,failed?Coral:Mint);
        else if (hub.Damaged) Status("Проверьте или восстановите файлы",hub.Warning??versions,Coral);
        else if (hub.Warning!=null) Status(hub.HasCopy?"Можно играть без сети":
            hub.Available!=null?"Пакет готов к установке":"Не удалось получить пакет",hub.Warning,Gold);
        else if (!hub.HasCopy) Status("Готово к установке",hub.Available!=null?
            $"{hub.Available.Info.Label}     /     Для установки нужно {Mb(Library.Required(hub.Available.Info))} МБ":"Выберите источник пакетов.");
        else if (hub.CanUpdate) Status("Доступна новая сборка",versions,Gold);
        else if (!hub.Match && hub.Original!=null) Status("Найдена локальная копия",versions,Gold);
        else Status("Игра готова к запуску",versions);
        if (retry!=null)
            footerButtons.Children.Add(Click("Повторить",retry,"primary"));
        else if (hub.Damaged && hub.Available!=null || hub.HasCopy && hub.CanUpdate)
            footerButtons.Children.Add(Click(InstallText(),InstallGame,"primary"));
        else if (page=="Игра" && !hub.HasCopy)
            footerButtons.Children.Add(Click("Выбрать папку",Choose));
        else if (hub.Client!=null && page!="Обновления")
            footerButtons.Children.Add(Click("Обновить лаунчер",()=>{Select("Обновления");return Task.CompletedTask;}));
        if (retry==null || page!="Файлы")
            footerButtons.Children.Add(Click("Проверить обновления",Refresh));
        if (failed && page!="Журнал")
            footerButtons.Children.Add(Click("Журнал",()=>{ Select("Журнал");return Task.CompletedTask; },"link"));
    }

    void ResetMessage()
    {
        retry=null;
        failed=false;
        message=hint="";
    }

    void Error(Exception ex,Func<Task> again)
    {
        hub.App.Log("Ошибка операции. "+ex);
        failed=true;
        retry=again;
        message=ex switch
        {
            UnauthorizedAccessException=>"Нет доступа к выбранной папке.",
            FileNotFoundException or DirectoryNotFoundException=>"Не найден файл. Проверьте папку или восстановите игру.",
            HttpRequestException or TaskCanceledException=>"Не удалось загрузить пакет. Проверьте подключение.",
            JsonException=>"Повреждена запись установки. Выберите другую папку.",
            InvalidDataException or IOException or InvalidOperationException=>ex.Message,
            _=>"Операция не выполнена. Подробности в журнале."
        };
        hint=hub.HasCopy && !hub.Damaged?"Можно запустить установленную игру.":"Проверьте файлы и источник обновлений.";
        if (!busy) Draw();
    }

    async Task Run(string name,Func<IProgress<Step>,CancellationToken,Task> job,
        Func<Task> again,string success="",bool cancel=true,bool startGame=false)
    {
        if (busy) return;
        busy=true;
        ResetMessage();
        message=name;
        using var cts=new CancellationTokenSource();
        active=cancel?cts:null;
        meter.IsVisible=true; meter.IsIndeterminate=true;
        Draw();
        var report=new Progress<Step>(step=>
        {
            if (!busy || currentJob!=cts || playing || cts.IsCancellationRequested) return;
            meter.IsIndeterminate=step.Total<=0;
            meter.Value=step.Fraction;
            Status(step.Name,step.Total>1?$"{step.Fraction:P0}     /     {Mb(step.Current)} из {Mb(step.Total)} МБ":name,Gold);
        });
        currentJob=cts;
        try
        {
            await Task.Run(()=>job(report,cts.Token));
            message=success;
            if (startGame || success!="" && hub.Warning!=null) hint=hub.Warning??"";
        }
        catch(OperationCanceledException) when(cts.IsCancellationRequested)
        {
            message="Операция отменена";
            retry=again;
            hub.App.Log(name+" отменено.");
        }
        catch(Exception ex) { Error(ex,again); }
        finally
        {
            playing=false;
            active=currentJob=null;
            meter.IsVisible=meter.IsIndeterminate=false;
            busy=false;ready=true;
            externalGame=hub.IsPlaying;
            if (closing) { quit=true;desktop.Shutdown(); }
            else if (!quit) Draw();
        }
    }
    CancellationTokenSource? currentJob;

    Task Refresh() => Run("Проверка обновлений",(_,ct)=>hub.Scan(ct),Refresh);
    Task Verify() => Run("Проверка игры",hub.Verify,Verify,"Все файлы проверены");
    Task InstallGame() => Run(InstallText(),(p,ct)=>hub.Apply(false,p,ct),InstallGame,
        hub.HasCopy||hub.Damaged?"Файлы игры обновлены":"Игра установлена");

    Task Change(string folder) => Run("Проверка папки",async (_,ct)=>
    {
        hub.ChooseFolder(folder);
        await hub.Scan(ct);
    },()=>Change(folder));

    Task Connect(string? input)
    {
        var source=string.IsNullOrWhiteSpace(input)?null:input.Trim();
        return Run("Проверка источника",async (_,ct)=>
        {
            await hub.UseFeed(source,ct);
            await hub.Scan(ct);
        },()=>Connect(source));
    }

    async Task Rollback()
    {
        if (busy) return;
        if (!await Ask("Вернуть предыдущую версию?",
            "Лаунчер переключит сборку игры. Профиль игрока и сохранения останутся на месте. Более старая игра может не поддерживать новые сохранения.","Вернуть")) return;
        await Run("Проверка предыдущей версии",(_,ct)=>hub.Rollback(ct),Rollback,"Возвращена предыдущая версия");
    }

    async Task InstallClient()
    {
        if (busy) return;
        if (!await Ask("Обновить лаунчер?",
            "Загрузится версия "+hub.Client?.Info.Version+". Лаунчер проверит файлы и перезапустится. Если новое окно не откроется, будет восстановлена рабочая версия.","Обновить")) return;
        bool restart=false;
        await Run("Обновление лаунчера",async (p,ct)=>
        {
            await hub.Apply(true,p,ct);
            restart=true;
        },InstallClient,"Перезапуск лаунчера");
        if (restart && !closing) { quit=true;desktop.Shutdown(Runtime.Restart); }
    }

    async Task Primary()
    {
        if (busy || externalGame) return;
        if (!hub.HasCopy || hub.Damaged)
        {
            if (hub.Available==null) await Refresh();
            else await InstallGame();
            return;
        }
        bool legacy=hub.Original!=null && !hub.Match;
        if (legacy && !await Ask("Открыть найденную копию?",
            "Подпись этой копии не подтверждена пакетом. Открывайте её, только если доверяете источнику.\n\n"+hub.Original!.Entry,"Открыть")) return;
        await Run("Подготовка игры",async (progress,_)=>
        {
            int code=await hub.Play(progress,()=>Dispatcher.UIThread.Post(()=>
            {
                if (!busy) return;
                playing=true;
                message="Игра запущена";
                hint="После выхода кнопку запуска можно использовать снова.";
                meter.IsVisible=false;
                Draw();
            }),legacy);
            if (code!=0) throw new IOException("Игра завершилась с ошибкой. Код "+code+".");
        },Primary,"",false,true);
    }
}
