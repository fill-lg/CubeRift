using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform.Storage;

namespace CubeRift.Launcher;

public sealed partial class MainWindow
{
    static long Mb(long size) => (size+1048575)/1048576;
    static Border Block(Control child,double padding=25) => new()
    {
        Background=Slate, CornerRadius=new CornerRadius(4),
        Padding=new Thickness(padding), Child=child
    };

    static Control Pane(Control content)
    {
        content.Margin=new Thickness(34,28);
        return new Border { Background=Brush("#101D31"),
            Child=new ScrollViewer { HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=content } };
    }

    Control Updates()
    {
        var main=GridOf("1.45*,18,*");
        var release=Vertical(16);
        bool unlocked=!busy && !externalGame;
        var info=hub.Available?.Info;
        release.Children.Add(Kicker(info==null?"Игра на диске":hub.HasCopy && hub.Match?"Текущая версия":
            hub.CanUpdate && hub.HasCopy?"Доступно обновление":"Доступная версия"));
        release.Children.Add(Label("Cube Rift  "+(info?.Version??hub.Current??""),29,White,FontWeight.Bold,true));
        if (info!=null)
        {
            release.Children.Add(Label($"Сборка {info.Build}   /   {Mb(info.Size)} МБ   /   Подпись проверена",13,Muted,wrap:true));
            release.Children.Add(new Border { Background=Brush("#2C405B"),Height=1,Margin=new Thickness(0,4) });
            foreach(var note in info.Notes)
            {
                var line=GridOf("Auto,*","Auto");
                Add(line,new Border { Width=6,Height=6,Background=Mint,VerticalAlignment=VerticalAlignment.Top,
                    Margin=new Thickness(0,7,13,0) });
                var text=Label(note,15,Pale,FontWeight.Medium,true);
                text.LineHeight=22;
                Add(line,text,1);
                release.Children.Add(line);
            }
            if (hub.CanUpdate || hub.Damaged)
            {
                release.Children.Add(Click(InstallText(),InstallGame,"primary",unlocked));
                release.Children.Add(Label($"Для установки потребуется {Mb(Library.Required(info))} МБ",13,Muted,wrap:true));
            }
        }
        else
        {
            release.Children.Add(Label(hub.Warning??"Нет доступного пакета.",15,Pale,wrap:true));
            release.Children.Add(Click("Проверить ещё раз",Refresh,"",unlocked));
        }
        Add(main,Block(release));
        var aside=Vertical(18);
        var game=Vertical(11);
        game.Children.Add(Kicker("Установлено"));
        game.Children.Add(Label(hub.Current??"Игра не установлена",20,White,FontWeight.SemiBold,true));
        if (hub.Original!=null)
            game.Children.Add(Label("Найдена отдельная копия. При установке она останется нетронутой.",14,Muted,wrap:true));
        if (hub.CanRollback || hub.CanRestoreOriginal)
            game.Children.Add(Click("Вернуть предыдущую версию",Rollback,"",unlocked));
        else if (hub.HasCopy && !hub.Damaged)
            game.Children.Add(Click("Перейти к игре",()=>{Select("Игра");return Task.CompletedTask;},"",unlocked));
        aside.Children.Add(Block(game));
        var client=Vertical(10);
        client.Children.Add(Kicker("Лаунчер"));
        client.Children.Add(Label("Версия "+version,20,White,FontWeight.SemiBold,true));
        if (hub.Client!=null)
        {
            client.Children.Add(Label("Доступна версия "+hub.Client.Info.Version,14,Gold,FontWeight.SemiBold,true));
            foreach(string note in hub.Client.Info.Notes)
                client.Children.Add(Label(note,14,Muted,wrap:true));
            client.Children.Add(Click("Обновить и перезапустить",InstallClient,"primary",unlocked));
        }
        else client.Children.Add(Label(hub.Warning==null?"Новых пакетов нет.":"Проверка обновлений недоступна.",14,Muted,wrap:true));
        aside.Children.Add(Block(client));
        Add(main,aside,2);
        return Pane(main);
    }

    Control LibraryView()
    {
        bool unlocked=!busy && !externalGame;
        var main=Vertical(17);
        var game=Vertical(12);
        var row=GridOf("*,Auto","Auto");
        Add(row,Kicker(hub.HasCopy?"Файлы игры":"Папка установки"));
        Add(row,Click("Выбрать папку",Choose,"",unlocked),1);
        game.Children.Add(row);
        var current=Label(hub.Folder,15,White,FontWeight.Medium,true);
        ToolTip.SetTip(current,hub.Folder);
        game.Children.Add(current);
        if(hub.Original!=null)
            game.Children.Add(Label("Обновления будут установлены отдельно в "+hub.Target,13,Muted,wrap:true));
        else if(!hub.HasCopy && hub.Available!=null)
            game.Children.Add(Label($"Для установки потребуется {Mb(Library.Required(hub.Available.Info))} МБ. Можно выбрать папку с установленной игрой.",14,Muted,wrap:true));
        if(hub.HasCopy || hub.Available!=null)
        {
            var buttons=Horizontal(10);
            if(hub.HasCopy)
                buttons.Children.Add(Click("Проверить файлы",Verify,"",unlocked &&
                    (hub.Installed!=null || hub.Available!=null && hub.Original?.Canonical(hub.Available.Info)==true)));
            if(hub.Available!=null)
                buttons.Children.Add(Click(InstallText(),InstallGame,hub.Damaged||!hub.HasCopy?"primary":"",unlocked));
            if(hub.CanRollback || hub.CanRestoreOriginal)
                buttons.Children.Add(Click("Вернуть предыдущую версию",Rollback,"",unlocked));
            game.Children.Add(buttons);
        }
        game.Children.Add(Label("Сохранения, настройки и купленные облики хранятся отдельно в профиле игры.",13,Muted,wrap:true));
        main.Children.Add(Block(game,22));
        var feed=Vertical(12);
        feed.Children.Add(Kicker("Источник обновлений"));
        feed.Children.Add(Label("По умолчанию лаунчер ищет подписанные выпуски на GitHub. Можно выбрать папку, свой адрес HTTPS или установку без сети.",14,Pale,wrap:true));
        var select=GridOf("*,10,Auto,10,Auto","Auto");
        var input=new TextBox { Text=hub.Paths.Feed is null or GameHub.Offline ? "" : hub.Paths.Feed,
            Watermark=hub.Paths.Feed==GameHub.Offline?"Встроенный пакет":"GitHub · fill-lg/CubeRift", IsEnabled=unlocked,MaxLength=2048 };
        Avalonia.Automation.AutomationProperties.SetName(input,"Папка пакетов или адрес HTTPS");
        Add(select,input);
        Add(select,Click("Обзор…",async () =>
        {
            var selected=await Folder("Папка с подписанными пакетами");
            if (selected!=null) input.Text=selected;
        },"",unlocked),2);
        Add(select,Click("Подключить",()=>Connect(string.IsNullOrWhiteSpace(input.Text) ? hub.Paths.Feed : input.Text),"",unlocked),4);
        feed.Children.Add(select);
        if (hub.Paths.Feed!=null)
            feed.Children.Add(Click("Искать выпуски на GitHub",()=>Connect(null),"link",unlocked));
        if (hub.Paths.Feed!=GameHub.Offline)
            feed.Children.Add(Click("Использовать только встроенный пакет",()=>Connect(GameHub.Offline),"link",unlocked));
        main.Children.Add(Block(feed,22));
        return Pane(main);
    }

    async Task<string?> Folder(string heading)
    {
        try
        {
            var folders=await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
                { Title=heading, AllowMultiple=false });
            using var folder=folders.FirstOrDefault();
            return folder?.TryGetLocalPath();
        }
        catch (Exception ex) { Error(ex,Refresh);return null; }
    }

    async Task Choose()
    {
        string? selected=await Folder("Выберите папку для установки или папку с CubeRift");
        if (selected!=null) await Change(selected);
    }

    Control Journal()
    {
        var wrapper=GridOf("*","Auto,*,Auto");
        wrapper.Background=Brush("#101D31");
        var header=GridOf("*,Auto","Auto");
        header.Margin=new Thickness(34,13);
        Add(header,Kicker("Журнал лаунчера"));
        Add(header,Click("Обновить",()=>{ Draw();return Task.CompletedTask; },"link"),1);
        Add(wrapper,header);
        string text;
        try { text=string.Join('\n',File.ReadLines(hub.App.LogPath).TakeLast(200).Reverse()); }
        catch(Exception ex) when (ex is IOException or UnauthorizedAccessException) { text="Журнал пуст."; }
        var log=new TextBox { Text=text,IsReadOnly=true,TextWrapping=TextWrapping.Wrap,AcceptsReturn=true,
            BorderThickness=new Thickness(0),FontSize=13,Foreground=Pale,Padding=new Thickness(18),
            VerticalAlignment=VerticalAlignment.Stretch,Margin=new Thickness(34,0),VerticalContentAlignment=VerticalAlignment.Top };
        ScrollViewer.SetVerticalScrollBarVisibility(log,ScrollBarVisibility.Auto);
        Add(wrapper,log,0,1);
        var location=Label(hub.App.LogPath,13,Muted,wrap:true);
        location.Margin=new Thickness(34,14);
        Add(wrapper,location,0,2);
        return wrapper;
    }

    async Task<bool> Ask(string heading,string explanation,string confirm)
    {
        var dialog=new Window { Width=502,Height=280,CanResize=false,Title="Cube Rift",
            WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Night,ShowInTaskbar=false };
        var body=GridOf("*","Auto,*,Auto");
        body.Margin=new Thickness(30);
        Add(body,Label(heading,21,White,FontWeight.Bold,true));
        Add(body,new ScrollViewer { Content=Label(explanation,15,Pale,wrap:true),
            Margin=new Thickness(0,14) },0,1);
        var buttons=Horizontal(12);
        buttons.HorizontalAlignment=HorizontalAlignment.Right;
        var cancel=Click("Отмена",()=>{dialog.Close(false);return Task.CompletedTask;});
        cancel.IsCancel=true;
        buttons.Children.Add(cancel);
        buttons.Children.Add(Click(confirm,()=>{dialog.Close(true);return Task.CompletedTask;},"primary"));
        Add(body,buttons,0,2);
        dialog.Content=body;
        return await dialog.ShowDialog<bool>(this);
    }
}
