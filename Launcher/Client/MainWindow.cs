using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Avalonia.VisualTree;
using System.Diagnostics;
using System.Text.Json;
using Shape = Avalonia.Controls.Shapes.Path;

namespace CubeRift.Launcher;

public sealed partial class MainWindow : Window
{
    static readonly IBrush Ink=Brush("#0C192D"), White=Brush("#F3F8FF"), Mint=Brush("#69E9D1"),
        Gold=Brush("#FFC75E"), Muted=Brush("#AEBDD4"), Pale=Brush("#D5E1F2"),
        Night=Brush("#0C1528"), Slate=Brush("#15243C"), Coral=Brush("#FFA398");
    readonly GameHub hub;
    readonly string version;
    readonly IClassicDesktopStyleApplicationLifetime desktop;
    readonly DispatcherTimer watch=new() { Interval=TimeSpan.FromSeconds(1) };
    readonly ContentControl frame=new() { HorizontalContentAlignment=HorizontalAlignment.Stretch,
        VerticalContentAlignment=VerticalAlignment.Stretch };
    readonly Bitmap party=Art("Party"), title=Art("Title"), cube=Art("Cube");
    readonly List<Button> navigation=[];
    readonly TextBlock channel=Label("",13,Muted), status=Label("",15,White,FontWeight.SemiBold),
        detail=Label("",13,Muted);
    readonly Border led=new() { Width=9,Height=9,CornerRadius=new CornerRadius(1) };
    readonly ProgressBar meter=new() { Height=4,Foreground=Mint,Background=Slate,Maximum=1,
        Minimum=0,VerticalAlignment=VerticalAlignment.Bottom,IsVisible=false };
    readonly StackPanel footerButtons=Horizontal(8);
    string page="Игра", message="", hint="";
    bool busy, playing, externalGame, failed, quit, ready, closing;
    CancellationTokenSource? active;
    Func<Task>? retry;

    static SolidColorBrush Brush(string color) => new(Color.Parse(color));
    static Bitmap Art(string name)
    {
        using var s=AssetLoader.Open(new Uri($"avares://RiftClient/Art/{name}.png"));
        return new Bitmap(s);
    }
    static Image Sprite(Bitmap b,double width)
    {
        var image=new Image { Source=b,Width=width,Stretch=Stretch.Uniform,
            HorizontalAlignment=HorizontalAlignment.Left };
        RenderOptions.SetBitmapInterpolationMode(image,BitmapInterpolationMode.None);
        return image;
    }
    static TextBlock Label(string s,double size,IBrush brush,FontWeight? weight=null,bool wrap=false) =>
        new() { Text=s,FontSize=size,Foreground=brush,FontWeight=weight??FontWeight.Normal,
            VerticalAlignment=VerticalAlignment.Center,TextTrimming=wrap?TextTrimming.None:TextTrimming.CharacterEllipsis,
            TextWrapping=wrap?TextWrapping.Wrap:TextWrapping.NoWrap };
    static TextBlock Kicker(string s)
    {
        var t=Label(s.ToUpperInvariant(),12,Mint,FontWeight.Bold);
        t.LetterSpacing=1.6;
        return t;
    }
    static StackPanel Horizontal(double gap=0) => new() { Orientation=Orientation.Horizontal,Spacing=gap };
    static StackPanel Vertical(double gap=0) => new() { Spacing=gap };
    static Grid GridOf(string columns,string rows="*") => new()
        { ColumnDefinitions=new ColumnDefinitions(columns),RowDefinitions=new RowDefinitions(rows) };
    static void Add(Grid g,Control c,int col=0,int row=0)
    { Grid.SetColumn(c,col); Grid.SetRow(c,row); g.Children.Add(c); }
    static Button Click(string caption,Func<Task> action,string style="",bool enabled=true)
    {
        var b=new Button { Content=caption,IsEnabled=enabled };
        AutomationProperties.SetName(b,caption);
        if (style.Length!=0) b.Classes.Add(style);
        b.Click+=async (_,_) => await action();
        return b;
    }
    static Shape Glyph(string data,IBrush tint,double w=18,double h=18) =>
        new() { Data=Geometry.Parse(data),Fill=tint,Width=w,Height=h,Stretch=Stretch.Uniform,
            VerticalAlignment=VerticalAlignment.Center };
    static LinearGradientBrush Fade(bool vertical,params (double offset,string color)[] stops)
    {
        var b=new LinearGradientBrush { StartPoint=new RelativePoint(0,0,RelativeUnit.Relative),
            EndPoint=new RelativePoint(vertical?0:1,vertical?1:0,RelativeUnit.Relative) };
        foreach(var (offset,color) in stops) b.GradientStops.Add(new GradientStop(Color.Parse(color),offset));
        return b;
    }

    public MainWindow(GameHub hub,string version,string ticket,
        IClassicDesktopStyleApplicationLifetime desktop)
    {
        this.hub=hub;
        this.version=version;
        this.desktop=desktop;
        Title="Cube Rift";
        Background=Night;
        Width=1080; Height=726;
        MinWidth=860; MinHeight=558;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;
        using(var stream=AssetLoader.Open(new Uri("avares://RiftClient/Art/Icon.png"))) Icon=new WindowIcon(stream);
        var body=GridOf("*","62,*,84");
        Add(body,TopBar());
        Add(body,frame,0,1);
        Add(body,BottomBar(),0,2);
        Content=body;
        KeyDown+=Shortcuts;
        Opened+=async (_,_) =>
        {
            Files.AtomicWrite(Path.Combine(hub.App.Data,ticket+".ready"),[]);
            externalGame=hub.IsPlaying;
            await Refresh();
            watch.Start();
        };
        Closing+=(_,ev) =>
        {
            if (busy && !quit && !playing)
            {
                ev.Cancel=true;
                closing=true;
                active?.Cancel();
                Status("Завершаем операцию", "Дождитесь безопасного закрытия окна.");
            }
        };
        Closed+=(_,_) => { watch.Stop(); party.Dispose(); title.Dispose(); cube.Dispose(); };
        watch.Tick+=(_,_) =>
        {
            if (busy) return;
            bool now=hub.IsPlaying;
            if (externalGame!=now) { externalGame=now; ResetMessage(); Draw(); }
        };
        Draw();
    }

    void Shortcuts(object? sender,KeyEventArgs e)
    {
        if (e.Key==Key.Escape)
        {
            if (active!=null) active.Cancel();
            else if (!busy && page!="Игра") Select("Игра");
            e.Handled=true;
        }
        else if (e.Key==Key.F5 && !busy) { _=Refresh(); e.Handled=true; }
    }

    Control TopBar()
    {
        var g=GridOf("Auto,*,Auto");
        g.Margin=new Thickness(25,0,29,0);
        var icon=Sprite(cube,40);
        icon.Margin=new Thickness(0,0,21,0);
        Add(g,icon);
        var tabs=Horizontal(6);
        foreach (string tab in new[]{"Игра","Обновления","Файлы","Журнал"})
        {
            var b=Click(tab,()=>{ Select(tab);return Task.CompletedTask; },"tab");
            tabs.Children.Add(b);
            navigation.Add(b);
        }
        Add(g,tabs,1);
        var meta=Horizontal(13);
        meta.Children.Add(channel);
        meta.Children.Add(new Border { Background=Brush("#30425C"),Width=1,Height=16 });
        meta.Children.Add(Label("v"+version,13,Pale,FontWeight.Medium));
        Add(g,meta,2);
        return g;
    }

    Control BottomBar()
    {
        var strip=GridOf("*");
        var g=GridOf("Auto,*,Auto");
        g.Margin=new Thickness(34,0,28,0);
        led.Margin=new Thickness(0,0,15,0);
        led.VerticalAlignment=VerticalAlignment.Center;
        Add(g,led);
        var lines=Vertical(4);
        lines.VerticalAlignment=VerticalAlignment.Center;
        lines.Margin=new Thickness(0,0,16,0);
        lines.Children.Add(status); lines.Children.Add(detail);
        Add(g,lines,1);
        footerButtons.VerticalAlignment=VerticalAlignment.Center;
        Add(g,footerButtons,2);
        Add(strip,g);
        Add(strip,meter);
        return strip;
    }

    void Select(string next)
    {
        if (busy && !playing) return;
        page=next;
        Draw();
    }

    void Draw()
    {
        foreach (var b in navigation)
        {
            bool selected=(string?)b.Content==page;
            b.Classes.Set("selected",selected);
            b.IsEnabled=!busy || playing;
        }
        bool update=hub.Client!=null || hub.HasCopy && hub.CanUpdate;
        channel.Text=update?"Есть обновление":hub.Paths.Feed switch
        {
            null => hub.CheckedGitHub?"GitHub Releases":"Встроенный пакет",
            GameHub.Offline => "Без сети",
            _ => Path.IsPathFullyQualified(hub.Feed)?"Своя папка":"Сервер обновлений"
        };
        channel.Foreground=update?Gold:Muted;
        frame.Content=page switch
        {
            "Обновления"=>Updates(),
            "Файлы"=>LibraryView(),
            "Журнал"=>Journal(),
            _=>Home()
        };
        Footer();
    }

    Control Home()
    {
        var hero=GridOf("*");
        hero.ClipToBounds=true;
        hero.Background=Brush("#101E35");
        var art=new Image { Source=party, Stretch=Stretch.UniformToFill,HorizontalAlignment=HorizontalAlignment.Stretch,
            VerticalAlignment=VerticalAlignment.Stretch };
        RenderOptions.SetBitmapInterpolationMode(art,BitmapInterpolationMode.HighQuality);
        Add(hero,art);
        Add(hero,new Border { Background=Fade(false,(0,"#FA071325"),(.24,"#D8081528"),(.45,"#53071427"),(.68,"#00071427")) });
        Add(hero,new Border { Background=Fade(true,(0,"#4A0B1527"),(.20,"#000B1527"),(.76,"#000B1527"),(1,"#AF0B1527")) });
        var overlay=GridOf("38*,62*");
        var panel=Vertical();
        panel.Width=282;
        panel.Children.Add(Kicker("Воксельный рогалик"));
        var logo=Sprite(title,277);
        logo.Margin=new Thickness(-3,13,0,16);
        panel.Children.Add(logo);
        var slogan=Label("Пройди через разлом.\nОдолей Стража.",20,White,FontWeight.SemiBold,true);
        slogan.LineHeight=27;
        slogan.Margin=new Thickness(0,0,0,30);
        panel.Children.Add(slogan);
        bool inGame=externalGame || playing;
        bool install=!hub.HasCopy || hub.Damaged;
        bool empty=install && hub.Available==null;
        string caption=inGame?"В ИГРЕ":!ready?"ПРОВЕРКА":empty?"ПОВТОРИТЬ":
            hub.Damaged?"ВОССТАНОВИТЬ":!hub.HasCopy?"УСТАНОВИТЬ":"ИГРАТЬ";
        var play=Click(caption,Primary,"primary",ready && !busy && !inGame);
        var inside=Horizontal(14);
        if (!empty && ready && !inGame)
            inside.Children.Add(Glyph(install?"M6 0H12V9H18L9 18L0 9H6Z M0 20H18V23H0Z":"M0 0 L15 10 L0 20Z",Ink,16,19));
        var action=Label(caption,caption.Length>11?18:21,Ink,FontWeight.Bold);
        if (!play.IsEnabled) action.Foreground=Pale;
        action.LetterSpacing=1.1;
        inside.Children.Add(action);
        play.Content=inside;
        play.Width=278; play.Height=64;
        panel.Children.Add(play);
        var chip=Label("",13,Muted);
        chip.Text=empty?"Выберите источник в разделе «Файлы»":install && hub.Available!=null?
            $"{Mb(hub.Available.Info.Size)} МБ  ·  Выбрать папку":hub.Current!=null?
            "Версия "+hub.Current:"Проверяем файлы игры";
        chip.Foreground=install?Mint:Pale;
        chip.HorizontalAlignment=HorizontalAlignment.Center;
        var secondary=Click(chip.Text,()=>{ Select(install?"Файлы":"Обновления");return Task.CompletedTask; },"link",!busy);
        secondary.Content=chip;
        secondary.HorizontalAlignment=HorizontalAlignment.Center;
        secondary.Margin=new Thickness(0,6,0,0);
        panel.Children.Add(secondary);
        var scale=new Viewbox { Child=panel,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,
            Margin=new Thickness(28,18,28,14) };
        Add(overlay,scale);
        Add(hero,overlay);
        return hero;
    }
}
