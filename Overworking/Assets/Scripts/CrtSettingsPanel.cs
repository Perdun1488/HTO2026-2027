using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Coordinates are in the original CRT artwork's 1448 x 1086 design space.
public sealed class CrtSettingsPanel : MonoBehaviour
{
    private const int Width = 1448, Height = 1086;
    // Only the glass area is drawn; the surrounding housing belongs to the scene.
    private static readonly Rect Glass = new Rect(222, 114, 1014, 745);
    private static readonly Color Ink = new Color32(255, 220, 184, 255);
    private static readonly Color DarkInk = new Color32(45, 27, 19, 255);
    private static readonly Rect DarkGlass = new Rect(274, 535, 214, 192);
    private static readonly Rect Amber = new Rect(458, 246, 35, 48);
    private readonly string[] en = { "Graphics", "Sound", "Controls", "General" };
    private readonly string[] ru = { "Графика", "Звук", "Управление", "Общее" };
    private readonly Rect[] icons = { new Rect(268,158,40,35), new Rect(279,322,49,44),
        new Rect(282,395,47,46), new Rect(278,466,52,48) };
    private WorkstationPreferences draft;
    private MainMenuController menu;
    private Texture2D artwork;
    private Font font;
    private RectTransform design, page;
    private static readonly Vector2Int[] resolutions = { new Vector2Int(1280,720), new Vector2Int(1920,1080) };
    private static readonly FullScreenMode[] displayModes =
        { FullScreenMode.ExclusiveFullScreen, FullScreenMode.FullScreenWindow, FullScreenMode.Windowed };
    private static readonly int[] rates = { 0, 30, 60, 120, 144, -1 };
    private int tab;

    public void SetOwner(MainMenuController owner) => menu = owner;

    private void Awake()
    {
        font = menu.newGame.font;
        artwork = Resources.Load<Texture2D>("SettingsMonitor");
        design = (RectTransform)new GameObject("CRT", typeof(RectTransform)).transform;
        design.SetParent(transform, false);
        design.sizeDelta = Glass.size;
        page = design;
        Patch("Screen glass", 0, 0, Glass.width, Glass.height, Glass);
        Resize();
    }

    private void OnEnable()
    {
        draft = WorkstationPreferences.Read();
        tab = 0;
        Draw();
    }

    private void OnRectTransformDimensionsChange() { if (design) Resize(); }
    private void Resize()
    {
        var area = ((RectTransform)transform).rect;
        design.localScale = new Vector3(area.width / Glass.width, area.height / Glass.height, 1f);
    }

    private string L(string english, string russian) => draft.russian ? russian : english;

    private RectTransform Region(string name, float x, float y, float w, float h)
    {
        var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        r.SetParent(page, false);
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0,1);
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,-y);
        return r;
    }

    private void Patch(string name,float x,float y,float w,float h,Rect sample)
    {
        var image = Region(name,x,y,w,h).gameObject.AddComponent<RawImage>();
        image.texture = artwork;
        image.uvRect = new Rect(sample.x/Width, 1-sample.yMax/Height, sample.width/Width, sample.height/Height);
        image.raycastTarget = false;
    }

    private void Label(string value,int x,int y,int w,int h,int size,bool center=false,bool dark=false)
    {
        var t = Region(value,x,y,w,h).gameObject.AddComponent<Text>();
        t.font = font; t.text = value; t.color = dark ? DarkInk : Ink;
        t.fontSize = size; t.resizeTextForBestFit = true;
        t.resizeTextMinSize = Mathf.Min(17,size); t.resizeTextMaxSize = size;
        t.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        t.raycastTarget = false;
    }

    private void Action(string name,int x,int y,int w,int h,Action click)
    {
        var r = Region(name,x,y,w,h);
        var surface = r.gameObject.AddComponent<Image>();
        var button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = surface;
        var colors = button.colors;
        colors.normalColor = Color.clear;
        colors.highlightedColor = new Color(1,.72f,.35f,.13f);
        colors.selectedColor = colors.highlightedColor;
        colors.pressedColor = new Color(1,.72f,.35f,.24f);
        colors.fadeDuration = 0f;
        button.colors = colors;
        button.onClick.AddListener(() => click());
    }

    private void Draw()
    {
        if (page != design) { page.gameObject.SetActive(false); Destroy(page.gameObject); }
        page = design;
        page = Region("Settings controls",-Glass.x,-Glass.y,Width,Height);
        Patch("Caption",315,152,760,39,new Rect(735,155,300,32));
        Label(L("Overworking -- Settings","Overworking -- Настройки"),324,150,740,42,28);
        Action("Minimize",1097,151,53,44,menu.Back);
        Action("Close",1150,151,50,44,menu.Back);
        Patch("Navigation",263,236,239,290,DarkGlass);
        var tabs = draft.russian ? ru : en;
        for(int i=0;i<tabs.Length;i++)
        {
            int index=i, y=241+i*72;
            if(tab==i) Patch("Selected tab",264,y,237,62,Amber);
            var source = i==0 && tab==0 ? new Rect(280,251,47,44) : icons[i];
            Patch("Tab icon",280,y+10,46,42,source);
            Label(tabs[i],349,y,146,62,27,false,i==tab);
            Action(en[i]+" tab",263,y,239,64,()=>{tab=index;Draw();});
        }
        Patch("Settings glass",516,200,687,540,DarkGlass);
        Label(tabs[tab],547,205,623,58,46);
        Patch("Heading rule",550,269,638,7,new Rect(550,269,638,7));
        switch(tab)
        {
            case 0: GraphicsPage(); break;
            case 1:
                SliderRow(301,L("Master volume","Общая громкость"),draft.volume,0,100,v=>draft.volume=v);
                SliderRow(416,L("Environment","Окружение"),draft.environmentVolume,0,100,v=>draft.environmentVolume=v);
                SliderRow(531,L("Interface","Интерфейс"),draft.interfaceVolume,0,100,v=>draft.interfaceVolume=v);
                break;
            case 2:
                SliderRow(301,L("Mouse sensitivity","Чувствительность"),draft.sensitivity,10,200,v=>draft.sensitivity=v);
                Toggle(402,L("Invert mouse Y","Инверсия мыши по Y"),draft.invert,()=>draft.invert=!draft.invert);
                Label(L("Click the monitor to use it. Middle-click to step away.",
                    "Нажмите на монитор, чтобы сесть за ПК. Нажмите колесо, чтобы отойти."),555,449,627,90,25);
                break;
            case 3:
                Choice(305,L("Game language","Язык игры"),L("English","Русский"),d=>draft.russian=!draft.russian);
                break;
        }
        Footer(267,762,190,L("<  Back","<  Назад"),menu.Back,false);
        Footer(751,765,222,L("Defaults","По умолчанию"),()=>{bool russian=draft.russian;draft=WorkstationPreferences.Defaults();draft.russian=russian;Draw();},false);
        Footer(1002,765,201,L("Apply","Применить"),()=>{draft.Commit();menu.RefreshLanguage();menu.Back();},true);
    }

    private void Footer(int x,int y,int w,string text,Action action,bool primary)
    {
        Patch("Button face",x+7,y+5,w-14,43,primary ? new Rect(1011,774,22,32) : new Rect(279,773,12,32));
        Label(text,x+4,y+2,w-8,49,28,true);
        Action(text,x,y,w,53,action);
    }

    private void GraphicsPage()
    {
        int mode = Array.IndexOf(displayModes,(FullScreenMode)draft.displayMode);
        string[] captions = { L("Fullscreen","Полный экран"), L("Borderless","Без рамки"), L("Windowed","В окне") };
        Choice(288,L("Display mode","Режим экрана"),captions[Mathf.Max(0,mode)],
            d=>draft.displayMode=(int)displayModes[Cycle(mode,d,displayModes.Length)]);
        Choice(338,L("Resolution","Разрешение"),draft.width+" x "+draft.height,d=>{
            int i=Cycle(Array.IndexOf(resolutions,new Vector2Int(draft.width,draft.height)),d,resolutions.Length);
            draft.width=resolutions[i].x; draft.height=resolutions[i].y;
        });
        string rate=draft.frameRate==0?"VSync":draft.frameRate<0?L("Unlimited","Без лимита"):draft.frameRate+" FPS";
        Choice(389,L("Frame rate","Частота кадров"),rate,d=>draft.frameRate=rates[Cycle(Array.IndexOf(rates,draft.frameRate),d,rates.Length)]);
        Patch("Divider",550,451,636,6,new Rect(550,451,636,6));
        string[] names=QualitySettings.names;
        var translated=new Dictionary<string,string>{{"Very Low","Очень низкое"},{"Low","Низкое"},{"Medium","Среднее"},{"High","Высокое"},{"Very High","Очень высокое"},{"Ultra","Ультра"}};
        string quality=names[Mathf.Clamp(draft.quality,0,names.Length-1)];
        if(draft.russian && translated.TryGetValue(quality,out var value)) quality=value;
        Choice(470,L("Graphics quality","Качество графики"),quality,d=>draft.quality=Cycle(draft.quality,d,names.Length));
        Toggle(518,L("Shadows","Тени"),draft.shadows,()=>draft.shadows=!draft.shadows);
        Toggle(554,"SSAO",draft.ssao,()=>draft.ssao=!draft.ssao,draft.post);
        Toggle(590,L("Post-processing","Постобработка"),draft.post,()=>draft.post=!draft.post);
        Toggle(626,L("Bloom","Свечение"),draft.glow,()=>draft.glow=!draft.glow,draft.post);
        Toggle(662,L("Film grain","Зернистость"),draft.grain,()=>draft.grain=!draft.grain,draft.post);
        Toggle(698,L("Volumetric lighting","Объёмное освещение"),draft.volumetric,()=>draft.volumetric=!draft.volumetric);
    }

    private static int Cycle(int index,int direction,int count) => index < 0
        ? (direction > 0 ? 0 : count - 1) : (index+direction+count)%count;

    private void SliderRow(int y,string title,int value,int minimum,int maximum,Action<int> change)
    {
        Label(title,555,y,475,42,27);
        var percent = Region("Value",1054,y,111,42).gameObject.AddComponent<Text>();
        percent.font = font;
        percent.fontSize = 25;
        percent.color = Ink;
        percent.alignment = TextAnchor.MiddleRight;
        percent.raycastTarget = false;
        var slider = Region(title+" slider",555,y+44,610,35).gameObject.AddComponent<Slider>();
        var track = Region("Track",555,y+57,610,9).gameObject.AddComponent<Image>();
        track.color = new Color32(92,62,47,255);
        track.raycastTarget = false;
        var trackArea = (RectTransform)new GameObject("Thumb area",typeof(RectTransform)).transform;
        trackArea.SetParent(slider.transform,false);
        trackArea.anchorMin = Vector2.zero; trackArea.anchorMax = Vector2.one;
        trackArea.offsetMin = new Vector2(11,0); trackArea.offsetMax = new Vector2(-11,0);
        var thumb = (RectTransform)new GameObject("Thumb",typeof(RectTransform)).transform;
        thumb.SetParent(trackArea,false);
        thumb.anchorMin = Vector2.zero;
        thumb.anchorMax = Vector2.up;
        thumb.sizeDelta = new Vector2(22,-6);
        var face = thumb.gameObject.AddComponent<Image>();
        face.color = Ink;
        slider.gameObject.AddComponent<Image>().color = Color.clear;
        slider.targetGraphic = face;
        slider.handleRect = thumb;
        slider.wholeNumbers = true;
        slider.minValue = minimum;
        slider.maxValue = maximum;
        slider.SetValueWithoutNotify(Mathf.Clamp(value,minimum,maximum));
        percent.text = slider.value+"%";
        slider.onValueChanged.AddListener(v=>{percent.text=v+"%";change((int)v);});
        slider.transform.SetAsLastSibling();
    }

    private void Choice(int y,string title,string value,Action<int> change)
    {
        Label(title,555,y,327,50,27);
        Patch("Selector",887,y+6,294,40,new Rect(887,294,294,40));
        Patch("Selector face",920,y+10,231,31,new Rect(922,303,26,22));
        Label(value,916,y+3,239,44,24,true);
        Action(title+" previous",864,y,50,50,()=>{change(-1);Draw();});
        Action(title+" next",1156,y,37,50,()=>{change(1);Draw();});
    }

    private void Toggle(int y,string title,bool value,Action change,bool enabled=true)
    {
        Label(title,577,y,498,38,27);
        Patch("Checkbox",1126,y+5,30,30,new Rect(1126,value?531:691,30,30));
        if(enabled) Action(title,566,y,597,39,()=>{change();Draw();});
        else
        {
            var shade=Region("Unavailable",566,y,597,39).gameObject.AddComponent<Image>();
            shade.color=new Color(.08f,.06f,.07f,.6f); shade.raycastTarget=false;
        }
    }
}
