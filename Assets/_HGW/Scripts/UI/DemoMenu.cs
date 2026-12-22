using System;
using System.Collections;
using HGW.Challenge;
using HGW.Tactical;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static HGW.ChallengeUI.IvoryRelief;
using static HGW.ChallengeUI.CardSurface;

namespace HGW.ChallengeUI
{
    [DefaultExecutionOrder(-110)]
    public sealed class DemoMenu : MonoBehaviour
    {
        enum Page { Play, Title, Pause, Options, Help, Restart, Leave, Quit, Loading }
        [SerializeField] bool titleScene;
        Page page;
        RectTransform screen, sheet;
        Font font, display;
        Button first;
        IslandExploration map;
        DemoSettings draft;
        ExpeditionStore store;
        ExpeditionSave save;
        bool continuing;
        static DemoMenu instance;
        int resumed=-1;
        float previousScale;
        AudioSource music, fx;
        AudioClip click, step, strike, spell;
        internal static bool Blocked => instance && (instance.page!=Page.Play || instance.resumed==Time.frameCount);
        internal static void Sound(bool move=false,bool cast=false)
        {
            if(instance) instance.fx.PlayOneShot(move?instance.step:cast?instance.spell:instance.strike);
        }
        void Awake()
        {
            instance=this;
            previousScale=Time.timeScale;
            DemoSettings.Load();
            map=GetComponent<IslandExploration>();
            if(titleScene)
            {
                gameObject.AddComponent<TitleCourt>();
                store=ExpeditionStore.Local;
                save=store.Load();
            }
            if(!EventSystem.current) new GameObject("Menu input",typeof(EventSystem),typeof(StandaloneInputModule));
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},32);
            display=Font.CreateDynamicFontFromOSFont(new[]{"STKaiti","KaiTi","SimSun","Microsoft YaHei"},92);
            var canvas=new GameObject("Front end",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),
                typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder=1000;
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900);
            scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            screen=(RectTransform)canvas.transform;
            gameObject.AddComponent<AudioListener>();
            music=gameObject.AddComponent<AudioSource>();
            fx=gameObject.AddComponent<AudioSource>();
            Volume(DemoSettings.Current);
            click=Resources.Load<AudioClip>("Chimes/Glass");
            step=Resources.Load<AudioClip>("Chimes/Step");
            strike=Resources.Load<AudioClip>("Chimes/Strike");
            spell=Resources.Load<AudioClip>("Chimes/Spell");
            music.clip=Resources.Load<AudioClip>("Chimes/Vigil");
            music.loop=true;
            music.Play();
            Show(titleScene?Page.Title:Page.Play);
        }

        void Volume(DemoSettings prefs)
        {
            music.volume=prefs.music*.075f;
            fx.volume=prefs.sound*.08f;
        }

        void OnDestroy()
        {
            if(instance==this)
            {
                instance=null;
                Time.timeScale=previousScale;
            }
            Destroy(font); Destroy(display);
        }

        Page Home => titleScene ? Page.Title : Page.Pause;
        void Update()
        {
            if(page==Page.Loading) return;
            bool back=Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.JoystickButton1);
            bool pause=Input.GetKeyDown(KeyCode.P);
            if(page==Page.Play)
            {
                if(pause || back && !map.UsesEscape) Show(Page.Pause);
                return;
            }
            if(back || pause && page==Page.Pause)
            {
                if(page==Page.Options) Volume(DemoSettings.Current);
                Show(page==Page.Pause?Page.Play:page==Page.Title?Page.Quit:Home);
                return;
            }
            if(page==Page.Title && Input.GetKeyDown(KeyCode.F1)) Show(Page.Help);
            if(page==Page.Title && Input.GetKeyDown(KeyCode.F2)) Show(Page.Options);
            if(!EventSystem.current.currentSelectedGameObject && first &&
                (Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.Return)))
                EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        Text Print(Transform parent,string value,float x,float y,float w,float h,int size,Color color,
            bool left=false,bool bold=false)
        {
            var t=Layer(parent,"Inscription",x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;
            t.fontSize=size;
            t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            t.alignment=left?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter;
            t.raycastTarget=false;
            t.color=color;
            t.text=value;
            return t;
        }

        Button Command(string label,float x,float y,float w,float h,Action action,bool primary=false)
        {
            var host=Layer(sheet,label,x,y,w,h);
            var button=host.gameObject.AddComponent<Button>();
            var face=Bind(host,primary?Blue:Ivory,Bronze,Cut.Button);
            Print(face,label,0,0,w,h,w<100?28:22,primary?Color.white:Letter,false,true);
            var focus=Add(face,Cut.Inlay,-18,h/2-6,12,12,Gold,Bronze,0);
            focus.gameObject.SetActive(false);
            button.gameObject.AddComponent<MenuFocus>().mark=focus.gameObject;
            button.onClick.AddListener(()=>{
                if(!host.gameObject.activeInHierarchy) return;
                action();
                fx.PlayOneShot(click);
            });
            if(!first) first=button;
            return button;
        }

        void Show(Page next)
        {
            if(sheet)
            {
                sheet.gameObject.SetActive(false);
                Destroy(sheet.gameObject);
            }
            first=null;
            page=next;
            if(!titleScene) Time.timeScale=next==Page.Play?previousScale:0;
            if(next==Page.Play)
            {
                resumed=Time.frameCount;
                EventSystem.current.SetSelectedGameObject(null);
                return;
            }
            sheet=Layer(screen,next.ToString(),0,0,0,0);
            sheet.anchorMin=Vector2.zero;
            sheet.anchorMax=Vector2.one;
            var curtain=sheet.gameObject.AddComponent<Image>();
            curtain.color=next==Page.Title?Color.clear:new Color(.09f,.15f,.23f,next==Page.Loading?.9f:.57f);
            var root=sheet;
            float w=next switch {Page.Title=>1600,Page.Options=>820,Page.Help=>860,_=>610};
            float h=next switch {Page.Title=>900,Page.Options=>780,Page.Help=>670,Page.Pause=>636,_=>350};
            sheet=Layer(root,"Page",0,0,w,h);
            sheet.anchorMin=sheet.anchorMax=sheet.pivot=Vector2.one*.5f;
            if(next!=Page.Title && next!=Page.Loading) Mount(sheet,Cut.Hall,Ivory,Bronze,6);
            switch(next)
            {
                case Page.Title: DrawTitle(); break;
                case Page.Restart:
                    Heading("开始新的远征？",w);
                    Print(sheet,"新远征将覆盖当前自动存档。",25,124,w-50,70,22,Wine);
                    Command("取消",83,225,202,60,()=>Show(Page.Title),true);
                    Command("确认覆盖",325,225,202,60,()=>Begin(false));
                    break;
                case Page.Pause:
                    map.RetrySave();
                    Heading("远征暂停",w);
                    Command("继续游戏",130,135,350,62,()=>Show(Page.Play),true);
                    Command("游戏设置",130,216,350,62,()=>Show(Page.Options));
                    Command("操作指南",130,297,350,62,()=>Show(Page.Help));
                    Command("返回标题",130,378,350,62,()=>Show(Page.Leave));
                    Command("退出游戏",130,459,350,62,()=>Show(Page.Quit));
                    Print(sheet,map.SaveStatus,36,546,w-72,45,18,map.SaveFailed?Wine:Quiet);
                    break;
                case Page.Options: Options(); break;
                case Page.Help: Help(); break;
                case Page.Leave:
                case Page.Quit:
                    bool quit=next==Page.Quit;
                    Heading(quit?"退出游戏？":"返回标题？",w);
                    Print(sheet,titleScene?"确认关闭棋灵决？":map.SaveStatus,25,124,w-50,70,21,Wine);
                    Command("取消",83,225,202,60,()=>Show(Home),true);
                    Command(quit?"确认退出":"返回标题",325,225,202,60,()=>{
                        if(!quit) Travel("MainMenu");
                        else
                        {
#if UNITY_EDITOR
                            UnityEditor.EditorApplication.ExitPlaymode();
#else
                            Application.Quit();
#endif
                        }
                    });
                    break;
                case Page.Loading:
                    Print(sheet,titleScene?(continuing?"正在读取远征…":"正在前往苏醒的教堂…"):"正在返回标题…",0,125,w,90,28,Ivory);
                    break;
            }
            sheet=root;
            if(first) EventSystem.current.SetSelectedGameObject(first.gameObject);
        }

        void DrawTitle()
        {
            Print(sheet,"Q I    L I N G    J U E",85,96,640,40,22,Gold);
            Rule(sheet,164,154,482);
            Print(sheet,"棋 灵 决",55,154,700,161,121,Letter,false,true).font=display;
            Rule(sheet,164,326,482);
            string detail=store.HasFiles?"存档无法读取，请检查备份":"暂无远征记录";
            if(save!=null)
            {
                string hero=!save.summoned?"未召唤":save.councillor?"皮城议员":"剑士";
                string note=store.Recovered?"备份恢复":save.pendingHex!=0?"待选强化":save.boss?"已通关":hero;
                var time=new DateTime(save.savedUtc,DateTimeKind.Utc).ToLocalTime();
                detail=$"{IslandCampaign.Names[save.region]}    ·    {note}    /    {time:MM.dd  HH:mm}";
            }
            Print(sheet,detail,90,343,630,41,20,Quiet);
            var resume=Command("继续游戏",237,403,336,62,()=>Begin(true),save!=null);
            if(save==null) { resume.interactable=false; first=null; }
            Command("开始远征",237,480,336,62,()=>{
                if(store.HasFiles) Show(Page.Restart); else Begin(false);
            },save==null);
            Command("游戏设置",237,557,336,59,()=>Show(Page.Options));
            Command("操作指南",237,631,336,59,()=>Show(Page.Help));
            Command("退出游戏",237,705,336,59,()=>Show(Page.Quit));
            Print(sheet,"群 岛 篇    /    DEMO    "+Application.version,142,808,526,38,18,Quiet);
        }

        void Begin(bool resume)
        {
            if(resume && save==null) return;
            continuing=resume;
            IslandExploration.BeginExpedition(store,resume?save:null);
            Travel("GameBoard");
        }

        void Heading(string label,float w)
        {
            Print(sheet,label,0,26,w,68,36,Letter,false,true);
            Rule(sheet,60,104,w-120);
        }

        void Options()
        {
            draft=DemoSettings.Current.Copy();
            Heading("游戏设置",820);
            int row=0;
            var refresh=new Action[8];
            void Setting(string label,string[] choices,Func<int> get,Action<int> set)
            {
                int y=124+row*65;
                Print(sheet,label,98,y,235,48,22,Letter,true);
                var value=Print(sheet,"",414,y,230,48,22,Blue,false,true);
                void Sync() => value.text=choices[get()];
                refresh[row++]=Sync;
                Sync();
                void Change(int delta)
                {
                    set((get()+delta+choices.Length)%choices.Length);
                    Volume(draft);
                    Sync();
                }
                Command("‹",343,y,56,46,()=>Change(-1));
                Command("›",661,y,56,46,()=>Change(1));
            }
            Setting("显示模式",new[]{"无边框全屏","窗口"},()=>draft.window,v=>draft.window=v);
            Setting("分辨率上限",new[]{"跟随屏幕","1280 × 720","1600 × 900","1920 × 1080","2560 × 1440","3840 × 2160"},()=>draft.resolution,v=>draft.resolution=v);
            Setting("画面质量",new[]{"流畅","均衡","精细"},()=>draft.quality,v=>draft.quality=v);
            Setting("帧率上限",new[]{"30 FPS","60 FPS","120 FPS","不限"},()=>draft.frameRate,v=>draft.frameRate=v);
            string[] volumes={"静音","10%","20%","30%","40%","50%","60%","70%","80%","90%","100%"};
            Setting("音乐音量",volumes,()=>draft.music,v=>draft.music=v);
            Setting("音效音量",volumes,()=>draft.sound,v=>draft.sound=v);
            Setting("视角灵敏度",new[]{"50%","75%","100%","125%","150%"},()=>draft.sensitivity,v=>draft.sensitivity=v);
            Setting("战斗动画速度",new[]{"1.0 ×","1.5 ×","2.0 ×"},()=>draft.speed,v=>draft.speed=v);
            Rule(sheet,60,654,700);
            Command("恢复默认",90,681,188,55,()=>{
                draft=new DemoSettings();
                Volume(draft);
                foreach(var update in refresh) update();
            });
            Command("取消",316,681,188,55,()=>{ Volume(DemoSettings.Current); Show(Home); });
            Command("应用设置",542,681,188,55,()=>{ draft.Save(); Show(Home); },true);
        }

        void Help()
        {
            Heading("操作指南",860);
            void Row(int y,string key,string text)
            {
                Print(sheet,key,85,y,212,39,20,Gold,true,true);
                Print(sheet,text,304,y,492,39,20,Letter,true);
            }
            Row(120,"探索   /   G、E","前往目标，靠近祭坛或双剑后按 E 交互。");
            Row(165,"左键","点击六角格移动，清空一座岛再过桥。");
            Row(210,"B、C、H","查看背包、英灵整备和海克斯。");
            Row(255,"右键拖动、滚轮","旋转视角，调整地图缩放或棋盘俯角。");
            Row(300,"R、左 Shift","复位视角，按住左 Shift 俯视。");
            Rule(sheet,78,357,704);
            Row(372,"战斗   /   左键","完成部署，轮到己方时操作当前行动棋子。");
            Row(417,"数字键或点击卡牌","选择技能后点目标格，Esc 取消选牌。");
            Row(462,"Alt、P","按住 Alt 查看引导，按 P 暂停或调整设置。");
            Print(sheet,"远征进度自动保存。战斗中退出，继续时回到开战前。",50,517,760,39,18,Wine);
            Command("返回",300,568,260,57,()=>Show(Home),true);
        }

        void Travel(string scene)
        {
            Show(Page.Loading);
            StartCoroutine(Load(scene));
        }
        IEnumerator Load(string scene)
        {
            yield return null;
            yield return SceneManager.LoadSceneAsync(scene);
        }
    }

    internal sealed class MenuFocus : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        internal GameObject mark;
        public void OnSelect(BaseEventData e) => mark.SetActive(true);
        public void OnDeselect(BaseEventData e) { if(mark) mark.SetActive(false); }
    }
}
