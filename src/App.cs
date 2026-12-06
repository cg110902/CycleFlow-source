using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CycleTool {
 public static class Theme {
  public static Color Bg=Color.FromArgb(23,24,43),Panel=Color.FromArgb(35,36,60),Field=Color.FromArgb(43,44,72),Accent=Color.FromArgb(112,92,255),Text=Color.FromArgb(229,230,249),Muted=Color.FromArgb(139,148,182),Green=Color.FromArgb(37,212,173),Orange=Color.FromArgb(255,172,52),Red=Color.FromArgb(247,70,84);
  static readonly string FontName=FontFamily.Families.Any(f=>f.Name=="Microsoft YaHei UI")?"Microsoft YaHei UI":"Noto Sans CJK SC";
  public static Font Font(float size=10, bool bold=false){return new Font(FontName,size,bold?FontStyle.Bold:FontStyle.Regular);}
  public static Button Button(string text,int x,int y,int w,int h,Control parent,Action click,Color? color=null){
   var b=new Button{Text=text,Bounds=new Rectangle(x,y,w,h),BackColor=color??Field,ForeColor=Text,FlatStyle=FlatStyle.Flat,Font=Font(9),UseCompatibleTextRendering=true,Cursor=Cursors.Hand,TabStop=true};
   b.FlatAppearance.BorderColor=color??Accent;b.FlatAppearance.BorderSize=1;b.Click+=(s,e)=>click();parent.Controls.Add(b);return b;
  }
  public static Label Label(string text,int x,int y,int w,int h,Control parent,Color? color=null,float size=10,bool bold=false){var l=new Label{Text=text,Bounds=new Rectangle(x,y,w,h),ForeColor=color??Muted,BackColor=Color.Transparent,Font=Font(size,bold),TextAlign=ContentAlignment.MiddleLeft};parent.Controls.Add(l);return l;}
 }
 public sealed class FloatWindow:Form {
  Label title,detail; Point drag; public Action<Point> Moved;
  public FloatWindow(){FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;TopMost=true;Size=new Size(360,68);BackColor=Theme.Bg;Opacity=.94;
   title=Theme.Label("● 待机",12,6,336,26,this,Theme.Orange,11,true);
   detail=Theme.Label("",12,32,336,28,this,null,9);
   MouseEventHandler down=(s,e)=>{if(e.Button==MouseButtons.Left)drag=e.Location;};
   MouseEventHandler move=(s,e)=>{if(e.Button==MouseButtons.Left){Location=new Point(Left+e.X-drag.X,Top+e.Y-drag.Y);if(Moved!=null)Moved(Location);}};
   MouseDown+=down;MouseMove+=move;title.MouseDown+=down;title.MouseMove+=move;detail.MouseDown+=down;detail.MouseMove+=move;
  }
  protected override bool ShowWithoutActivation{get{return true;}}
  protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x80;return p;}}
  public void UpdateState(string t,string d,bool running){title.Text=t;detail.Text=d;title.ForeColor=running?Theme.Green:Theme.Orange;}
 }
 public sealed class CaptureDialog:Form {
  public string Result; Label value; string candidate;
  public CaptureDialog(string current){Text="录制按键";Font=Theme.Font();Size=new Size(420,220);StartPosition=FormStartPosition.CenterParent;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=false;BackColor=Theme.Panel;ForeColor=Theme.Text;KeyPreview=true;
   Theme.Label("请按下快捷键（支持 Ctrl / Alt / Shift 组合）",20,15,375,34,this,Theme.Muted,10);
   value=Theme.Label(current,20,59,375,43,this,Theme.Accent,20,true);
   Theme.Label("Pause 保留为紧急停止；按 Esc 取消",20,106,375,22,this);
   var ok=Theme.Button("确认",205,140,85,30,this,()=>{if(candidate!=null){Result=candidate;DialogResult=DialogResult.OK;}},Theme.Accent);
   var cancel=Theme.Button("取消",300,140,85,30,this,()=>{DialogResult=DialogResult.Cancel;});CancelButton=cancel;
   KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){DialogResult=DialogResult.Cancel;return;}if(Chord.IsModifier((int)e.KeyCode))return;
    string k=(e.Control?"Ctrl+":"")+(e.Alt?"Alt+":"")+(e.Shift?"Shift+":"")+e.KeyCode;
    try{candidate=Chord.Parse(k).ToString();value.Text=candidate;ok.Focus();}catch(Exception ex){value.Font=Theme.Font(9);value.Text=ex.Message;}e.SuppressKeyPress=true;};
  }
 }
 public sealed class HotkeyWatch{public int Id;public Chord Chord;public bool Registered;public bool Prev;}
 public sealed class ActionEditor:Panel {
  CheckBox enabled;Button key;ComboBox mode;NumericUpDown seconds,hz,press;bool loading;
  public Action Changed;public Action<Button> Record;
  public ActionEditor(string title){Size=new Size(474,189);BackColor=Theme.Field;
   enabled=new CheckBox{Text=title,Bounds=new Rectangle(16,8,180,28),ForeColor=Theme.Text,Font=Theme.Font(11,true)};Controls.Add(enabled);
   key=Theme.Button("F5",16,47,145,38,this,()=>{if(Record!=null)Record(key);});key.Font=Theme.Font(14,true);
   mode=new ComboBox{Bounds=new Rectangle(180,50,272,30),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Theme.Panel,ForeColor=Theme.Text,FlatStyle=FlatStyle.Flat};mode.Items.AddRange(new object[]{"点按一次","连续点按","长按不松"});Controls.Add(mode);
   Theme.Label("持续时间（秒）",16,95,140,23,this);Theme.Label("频率（Hz）",178,95,130,23,this);Theme.Label("点按按住（ms）",326,95,138,23,this);
   seconds=Num(16,122,143,.001m,86400,3);hz=Num(178,122,130,1,500,1);press=Num(326,122,126,1,5000,0);
   Theme.Label("连点时按住时长会限制为周期的一半；长按不使用频率。",16,158,440,24,this,null,8);
   enabled.CheckedChanged+=(s,e)=>Notify();mode.SelectedIndexChanged+=(s,e)=>Notify();seconds.ValueChanged+=(s,e)=>Notify();hz.ValueChanged+=(s,e)=>Notify();press.ValueChanged+=(s,e)=>Notify();
  }
  NumericUpDown Num(int x,int y,int w,decimal min,decimal max,int decimals){var n=new NumericUpDown{Bounds=new Rectangle(x,y,w,29),Minimum=min,Maximum=max,DecimalPlaces=decimals,BackColor=Theme.Panel,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle,Increment=decimals==3?.1m:1m};Controls.Add(n);return n;}
  void Notify(){key.Enabled=enabled.Checked;mode.Enabled=enabled.Checked;seconds.Enabled=enabled.Checked&&mode.SelectedIndex!=0;hz.Enabled=enabled.Checked&&mode.SelectedIndex==1;press.Enabled=enabled.Checked&&mode.SelectedIndex!=2;if(!loading&&Changed!=null)Changed();}
  public void LoadSpec(ActionSpec a){loading=true;enabled.Checked=a.Enabled;key.Text=a.Key;mode.SelectedIndex=a.Mode=="tap"?0:a.Mode=="repeat"?1:2;seconds.Value=(decimal)a.Seconds;hz.Value=(decimal)a.Hz;press.Value=(decimal)a.PressMs;loading=false;Notify();}
  public ActionSpec Read(){return new ActionSpec{Enabled=enabled.Checked,Key=key.Text,Mode=mode.SelectedIndex==0?"tap":mode.SelectedIndex==1?"repeat":"hold",Seconds=(double)seconds.Value,Hz=(double)hz.Value,PressMs=(double)press.Value};}
  public void Recorded(){Notify();}
 }
 public sealed class MainForm:Form {
  NativeInput native;FlowEngine engine;Settings settings;Profile draft;ListView list;ComboBox schemes;TextBox stepName;CheckBox stepEnabled,targetCheck;NumericUpDown wait;
  ActionEditor actionA,actionB;Button hotkey,run,stopBtn;Label state,detail,backendLabel;FloatWindow floating;
  TabControl tabs;TabPage flowTab,clickerTab,targetTab,secTab,helpTab;
  CheckBox floatCheck,soundCheck,clickerCheck,clicker2Check,elevCheck;Button clicker1Key,clicker2Key;NumericUpDown clicker1Interval,clicker1Hold,clicker2Interval,clicker2Hold;Label clickerInfo,clickerMini,saveState,targetLabel,permLabel,editorTitle,footer;
  ListView procList;TextBox procSearch;List<NativeInput.WinInfo> procCache=new List<NativeInput.WinInfo>();int ownPid;
  ComboBox backendCombo,deviceCombo,modeCombo;
  System.Windows.Forms.Timer timer;readonly Stopwatch clock=Stopwatch.StartNew();readonly AutoResetEvent wake=new AutoResetEvent(false);
  Thread worker;volatile bool closing;bool loading;volatile bool dirty,capture;int selected=-1;IntPtr target;volatile bool targetLocked;int captureTicks;bool previousRunning;
  ClickerEngine clicker,clicker2;volatile HotkeyWatch[] watches;string hotkeyRegFail="";bool adminRestart,warnedElevated;double lastFlowHot=-1e7,lastPauseHot=-1e7;readonly bool preview;
  public MainForm(bool preview){this.preview=preview;settings=preview?new Settings():Store.Load();draft=settings.Profiles[settings.Selected].Clone();ownPid=Process.GetCurrentProcess().Id;Text="轮换流程 · CycleFlow 0.8";ClientSize=new Size(1220,840);FormBorderStyle=FormBorderStyle.FixedSingle;MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;BackColor=Theme.Bg;ForeColor=Theme.Text;Font=Theme.Font();AutoScaleMode=AutoScaleMode.Dpi;
   Build();native=new NativeInput(preview);engine=new FlowEngine(native,draft);clicker=new ClickerEngine(native,ClickerEngine.Lane);clicker.Configure(Chord.Parse(settings.ClickerKey),1000.0/settings.ClickerIntervalMs,settings.ClickerMs);clicker2=new ClickerEngine(native,ClickerEngine.Lane2);clicker2.Configure(Chord.Parse(settings.Clicker2Key),1000.0/settings.Clicker2IntervalMs,settings.Clicker2Ms);
   native.OnKey=(k,c,a,s)=>{if(capture||closing)return false;var ws=watches;if(ws==null)return false;int hit=0;foreach(var w in ws)if(w.Chord.Match(k,c,a,s)){if(!w.Registered)hit=w.Id;break;}
    if(hit==0||(hit==1&&dirty))return false;
    try{BeginInvoke((Action)(()=>HandleHotkeyPress(hit)));}catch{return false;}return true;};
   UpdateBackendUi();UpdatePermUi();LoadTargetTabState();
   floating=new FloatWindow();floating.Location=new Point(settings.FloatX,settings.FloatY);if(!Screen.AllScreens.Any(s=>s.WorkingArea.IntersectsWith(new Rectangle(floating.Location,floating.Size))))floating.Location=new Point(50,80);floating.Moved=p=>{settings.FloatX=p.X;settings.FloatY=p.Y;};
   RefreshSchemes();Rebuild(0);RefreshHotkeys();LoadClickerControls();UpdateClickerUi();UpdateTargetUi();
   timer=new System.Windows.Forms.Timer{Interval=50};timer.Tick+=(s,e)=>RefreshState();
   Shown+=(s,e)=>{if(preview){Close();return;}NativeInput.timeBeginPeriod(1);worker=new Thread(Work){IsBackground=true};worker.Start();timer.Start();if(settings.Float)floating.Show(this);if(Store.LoadWarning!="")MessageBox.Show(this,Store.LoadWarning);};
   FormClosing+=(s,e)=>{if(!preview&&!adminRestart&&!Discard()){e.Cancel=true;return;}closing=true;timer.Stop();clicker.TurnOff();clicker2.TurnOff();engine.Stop();UnregisterOSHotkeys();wake.Set();if(worker!=null)worker.Join(2000);floating.Close();native.Dispose();if(!preview){NativeInput.timeEndPeriod(1);Persist();}};
  }
  void Build(){
   var header=new Panel{Bounds=new Rectangle(16,12,1188,48),BackColor=Color.FromArgb(19,20,37)};Controls.Add(header);
   Theme.Label("轮换流程",16,0,160,48,header,Theme.Text,17,true);Theme.Label("CYCLE FLOW / 0.8",176,0,150,48,header,null,10);
   backendLabel=Theme.Label("输入后端",600,0,250,48,header,null,10);
   var strip=new Panel{Bounds=new Rectangle(16,64,1188,56),BackColor=Theme.Panel};Controls.Add(strip);
   hotkey=Theme.Button(settings.Profiles[settings.Selected].GlobalKey,10,7,120,42,strip,()=>RecordHotkey());hotkey.Font=Theme.Font(16,true);hotkey.ForeColor=Theme.Accent;
   Theme.Label("启停键（点击修改）",10,0,130,18,strip,Theme.Muted,8);
   run=Theme.Button("▶ 开始循环",140,7,160,42,strip,Toggle,Theme.Accent);run.Font=Theme.Font(13,true);
   stopBtn=Theme.Button("■ 紧急停止",310,7,120,42,strip,Stop,Theme.Red);stopBtn.Font=Theme.Font(11,true);
   state=Theme.Label("● 等待开始",440,4,300,26,strip,Theme.Text,12,true);
   detail=Theme.Label("启停键开始 / 停止循环与连点；Pause 急停",440,30,530,24,strip,null,9);
   floatCheck=new CheckBox{Text="浮窗",Checked=settings.Float,ForeColor=Theme.Text,Bounds=new Rectangle(978,4,64,24),Font=Theme.Font(9)};strip.Controls.Add(floatCheck);
   soundCheck=new CheckBox{Text="提示音",Checked=settings.Sound,ForeColor=Theme.Text,Bounds=new Rectangle(978,28,80,24),Font=Theme.Font(9)};strip.Controls.Add(soundCheck);
   Theme.Label("连点器",1064,4,110,24,strip,null,9);
   clickerMini=Theme.Label("",1064,28,120,24,strip,Theme.Muted,9);
   floatCheck.CheckedChanged+=(s,e)=>{settings.Float=floatCheck.Checked;if(floating!=null){if(floatCheck.Checked)floating.Show(this);else floating.Hide();}};
   soundCheck.CheckedChanged+=(s,e)=>settings.Sound=soundCheck.Checked;
   tabs=new TabControl{Bounds=new Rectangle(16,128,1188,674),DrawMode=TabDrawMode.OwnerDrawFixed,ItemSize=new Size(130,32),SizeMode=TabSizeMode.Fixed,Font=Theme.Font(10)};
   tabs.DrawItem+=(s,e)=>{bool sel=(e.State&DrawItemState.Selected)!=0;using(var b=new SolidBrush(sel?Theme.Accent:Theme.Panel))e.Graphics.FillRectangle(b,e.Bounds);TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,Theme.Font(10,sel),e.Bounds,sel?Theme.Text:Theme.Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};
   flowTab=new TabPage("流程"){BackColor=Theme.Bg,Padding=new Point(10,8)};
   clickerTab=new TabPage("连点器"){BackColor=Theme.Bg,Padding=new Point(10,8)};
   targetTab=new TabPage("目标窗口"){BackColor=Theme.Bg,Padding=new Point(10,8)};
   secTab=new TabPage("安全与驱动"){BackColor=Theme.Bg,Padding=new Point(10,8)};
   helpTab=new TabPage("说明"){BackColor=Theme.Bg,Padding=new Point(10,8)};
   tabs.TabPages.AddRange(new[]{flowTab,clickerTab,targetTab,secTab,helpTab});
   tabs.SelectedIndexChanged+=(s,e)=>{if(tabs.SelectedTab==targetTab)FillProcList();};
   Controls.Add(tabs);
   BuildFlowTab();BuildClickerTab();BuildTargetTab();BuildSecTab();BuildHelpTab();
   footer=Theme.Label("",16,808,1188,18,this,null,8);
  }
  void BuildFlowTab(){
   var side=new Panel{Bounds=new Rectangle(6,6,210,616),BackColor=Theme.Panel};flowTab.Controls.Add(side);
   Theme.Label("流程方案",12,8,180,24,side,null,10,true);schemes=new ComboBox{Bounds=new Rectangle(12,36,186,29),DropDownStyle=ComboBoxStyle.DropDownList,BackColor=Theme.Field,ForeColor=Theme.Text,FlatStyle=FlatStyle.Flat};side.Controls.Add(schemes);
   schemes.SelectedIndexChanged+=(s,e)=>{if(loading||schemes.SelectedIndex<0||schemes.SelectedIndex==settings.Selected)return;int i=schemes.SelectedIndex;if(!Discard()){RefreshSchemes();return;}Stop();settings.Selected=i;draft=settings.Profiles[i].Clone();dirty=false;RefreshSchemes();Rebuild(0);engine.Apply(draft);RefreshHotkeys();hotkey.Text=draft.GlobalKey;Persist();};
   Theme.Button("新建",12,74,56,28,side,()=>Manage("new"));Theme.Button("复制",72,74,56,28,side,()=>Manage("copy"));Theme.Button("删除",132,74,66,28,side,()=>Manage("delete"));
   Theme.Button("重命名方案",12,108,88,28,side,()=>Manage("rename"));Theme.Button("导入",104,108,42,28,side,ImportProfiles);Theme.Button("导出",150,108,48,28,side,ExportProfile);
   Theme.Label("无限循环 · 从上到下执行\n停止后重新开始将回到首步",12,150,190,52,side,null,9);
   Theme.Button("保存并应用流程",12,540,186,39,side,Save,Theme.Accent);saveState=Theme.Label("已保存",12,584,190,26,side,Theme.Green,9);
   Theme.Label("执行顺序",240,6,140,26,flowTab,Theme.Text,12,true);Theme.Label("勾选启用 · 双键同时开始 · 修改后需保存",390,10,330,22,flowTab,null,9);
   list=new ListView{Bounds=new Rectangle(240,40,442,478),View=View.Details,FullRowSelect=true,HideSelection=false,CheckBoxes=true,MultiSelect=false,BackColor=Theme.Panel,ForeColor=Theme.Text,BorderStyle=BorderStyle.None,HeaderStyle=ColumnHeaderStyle.Nonclickable,Font=Theme.Font(10)};
   var rowImages=new ImageList{ImageSize=new Size(1,40),ColorDepth=ColorDepth.Depth32Bit};rowImages.Images.Add(new Bitmap(1,40));list.SmallImageList=rowImages;list.OwnerDraw=true;
   list.DrawColumnHeader+=(s,e)=>{using(var brush=new SolidBrush(Theme.Panel))e.Graphics.FillRectangle(brush,e.Bounds);TextRenderer.DrawText(e.Graphics,e.Header.Text,Theme.Font(9,true),e.Bounds,Theme.Muted,TextFormatFlags.Left|TextFormatFlags.VerticalCenter);};
   list.DrawItem+=(s,e)=>{};
   list.DrawSubItem+=(s,e)=>{var rect=e.Bounds;using(var brush=new SolidBrush(e.Item.Selected?Theme.Field:Theme.Panel))e.Graphics.FillRectangle(brush,rect);if(e.ColumnIndex==0){ControlPaint.DrawCheckBox(e.Graphics,new Rectangle(rect.X+3,rect.Y+(rect.Height-14)/2,14,14),e.Item.Checked?ButtonState.Checked:ButtonState.Normal);rect.X+=24;rect.Width-=24;}TextRenderer.DrawText(e.Graphics,e.SubItem.Text,list.Font,rect,e.Item.ForeColor,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);};
   list.Columns.Add("步骤 / 名称",172);list.Columns.Add("按键",122);list.Columns.Add("动作 + 等待",140);flowTab.Controls.Add(list);
   list.SelectedIndexChanged+=(s,e)=>{if(loading||list.SelectedIndices.Count==0)return;selected=list.SelectedIndices[0];LoadEditor();};
   list.ItemCheck+=(s,e)=>{if(loading)return;if(e.Index<draft.Steps.Count&&draft.Steps[e.Index].Enabled!=(e.NewValue==CheckState.Checked)){draft.Steps[e.Index].Enabled=e.NewValue==CheckState.Checked;loading=true;if(selected==e.Index)stepEnabled.Checked=e.NewValue==CheckState.Checked;loading=false;Changed();}};
   Theme.Button("＋ 添加",240,526,88,32,flowTab,Add);Theme.Button("复制步骤",337,526,98,32,flowTab,CopyStep);Theme.Button("删除",444,526,70,32,flowTab,Delete);Theme.Button("↑",523,526,72,32,flowTab,()=>MoveStep(-1));Theme.Button("↓",604,526,78,32,flowTab,()=>MoveStep(1));
   var editor=new Panel{Bounds=new Rectangle(692,6,482,616),BackColor=Theme.Panel};flowTab.Controls.Add(editor);
   editorTitle=Theme.Label("步骤编辑",16,8,240,26,editor,Theme.Text,12,true);stepEnabled=new CheckBox{Text="启用此步骤",Bounds=new Rectangle(330,10,130,26),ForeColor=Theme.Text};editor.Controls.Add(stepEnabled);
   stepName=new TextBox{Bounds=new Rectangle(16,42,444,30),BackColor=Theme.Field,ForeColor=Theme.Text,MaxLength=60,BorderStyle=BorderStyle.FixedSingle};editor.Controls.Add(stepName);
   actionA=new ActionEditor("按键 A"){Location=new Point(8,84)};actionB=new ActionEditor("按键 B（与 A 并行）"){Location=new Point(8,282)};editor.Controls.Add(actionA);editor.Controls.Add(actionB);
   actionA.Record=b=>RecordAction(b,actionA);actionB.Record=b=>RecordAction(b,actionB);actionA.Changed=EditorChanged;actionB.Changed=EditorChanged;
   Theme.Label("全部动作完成后，额外等待",10,486,240,28,editor,Theme.Text,10);wait=new NumericUpDown{Bounds=new Rectangle(254,484,140,29),Minimum=0,Maximum=86400,DecimalPlaces=3,Increment=.1m,BackColor=Theme.Field,ForeColor=Theme.Text};editor.Controls.Add(wait);Theme.Label("秒",400,486,35,28,editor);
   Theme.Label("两者都关时可作为纯等待步骤；先完成较短动作，等较长动作结束，再进入额外等待。",10,520,456,44,editor,null,9);
   Theme.Label("所有修改均需点击左侧“保存并应用流程”。",10,572,456,24,editor,Theme.Orange,9);
   stepName.TextChanged+=(s,e)=>EditorChanged();stepEnabled.CheckedChanged+=(s,e)=>EditorChanged();wait.ValueChanged+=(s,e)=>EditorChanged();
  }
  void BuildClickerTab(){
   Theme.Label("连点器跟随启停键：按启停键开始循环时自动开始无限连点；停止或 Pause 时一起停止。",16,10,700,30,clickerTab,Theme.Text,12,true);
   Theme.Label("与流程步骤同时进行、互不影响；按键不支持鼠标、Win 组合键；Pause 急停全部。",16,40,700,24,clickerTab,null,9);
   clickerCheck=new CheckBox{Text="启用连点器",Checked=settings.ClickerEnabled,ForeColor=Theme.Text,Bounds=new Rectangle(16,76,200,28),Font=Theme.Font(11,true)};clickerTab.Controls.Add(clickerCheck);
   var g1=new Panel{Bounds=new Rectangle(8,116,600,120),BackColor=Theme.Field};clickerTab.Controls.Add(g1);
   Theme.Label("第一个按键",16,10,100,28,g1,Theme.Text);clicker1Key=Theme.Button(settings.ClickerKey,120,6,130,40,g1,()=>RecordClickerKey(clicker1Key,false));clicker1Key.Font=Theme.Font(14,true);
   Theme.Label("间隔（ms）",270,10,80,28,g1,Theme.Text);clicker1Interval=NumClicker(g1,350,8,110,2,1000);
   Theme.Label("按住（ms）",470,10,70,28,g1,Theme.Text);clicker1Hold=NumClicker(g1,545,8,45,1,5000);
   Theme.Label("每次点击 = 按住指定时长，然后等待到下一个间隔，无限循环。",16,66,560,24,g1,null,9);
   var g2=new Panel{Bounds=new Rectangle(8,246,600,150),BackColor=Theme.Field};clickerTab.Controls.Add(g2);
   clicker2Check=new CheckBox{Text="启用第二个按键",Checked=settings.Clicker2Enabled,ForeColor=Theme.Text,Bounds=new Rectangle(16,8,200,26)};g2.Controls.Add(clicker2Check);
   Theme.Label("第二个按键",16,48,100,28,g2,Theme.Text);clicker2Key=Theme.Button(settings.Clicker2Key,120,44,130,40,g2,()=>RecordClickerKey(clicker2Key,true));clicker2Key.Font=Theme.Font(14,true);
   Theme.Label("间隔（ms）",270,48,80,28,g2,Theme.Text);clicker2Interval=NumClicker(g2,350,46,110,2,1000);
   Theme.Label("按住（ms）",470,48,70,28,g2,Theme.Text);clicker2Hold=NumClicker(g2,545,46,45,1,5000);
   Theme.Label("例如一个键负责平移、一个键负责拾取，两个键各自按自己的节奏无限点击。",16,100,560,24,g2,null,9);
   clickerInfo=Theme.Label("",16,420,700,52,clickerTab,null,10,true);
   Theme.Label("规则：两个连点按键不能相同；都不能与流程启停键相同（保存时自动校验）。\n修改即时生效并保存；不想连点时取消上面的“启用连点器”即可。",16,484,700,44,clickerTab,null,9);
   clickerCheck.CheckedChanged+=(s,e)=>{settings.ClickerEnabled=clickerCheck.Checked;if(!clickerCheck.Checked){clicker.TurnOff();clicker2.TurnOff();}else if(engine.Read(clock.Elapsed.TotalMilliseconds).Running){clicker.TurnOn(clock.Elapsed.TotalMilliseconds);clicker2.TurnOn(clock.Elapsed.TotalMilliseconds);}Persist();UpdateClickerUi();};
   clicker2Check.CheckedChanged+=(s,e)=>ApplyClicker();
   clicker1Interval.ValueChanged+=(s,e)=>ApplyClicker();clicker1Hold.ValueChanged+=(s,e)=>ApplyClicker();
   clicker2Interval.ValueChanged+=(s,e)=>ApplyClicker();clicker2Hold.ValueChanged+=(s,e)=>ApplyClicker();
  }
  NumericUpDown NumClicker(Control parent,int x,int y,int w,int min,int max){var n=new NumericUpDown{Bounds=new Rectangle(x,y,w,30),Minimum=min,Maximum=max,BackColor=Theme.Panel,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle};parent.Controls.Add(n);return n;}
  void BuildTargetTab(){
   Theme.Label("输出模式",16,12,80,30,targetTab,Theme.Text);modeCombo=new ComboBox{Bounds=new Rectangle(100,10,220,30),DropDownStyle=ComboBoxStyle.DropDownList};modeCombo.Items.AddRange(new object[]{"前台焦点模式（默认）","后台窗口模式（实验性）"});modeCombo.SelectedIndex=native!=null&&native.Background?1:0;targetTab.Controls.Add(modeCombo);
   Theme.Label("前台：按键发给当前前台窗口；后台：按键以消息直发绑定的窗口（仅对读窗口消息的程序有效）。",340,12,800,30,targetTab,null,9);
   targetCheck=new CheckBox{Text="目标窗口保护（前台模式：失焦立即停止）",Checked=targetLocked,ForeColor=Theme.Text,Bounds=new Rectangle(16,52,420,28)};targetTab.Controls.Add(targetCheck);
   targetCheck.CheckedChanged+=(s,e)=>{if(loading)return;if(!native.Background)targetLocked=targetCheck.Checked&&target!=IntPtr.Zero;};
   modeCombo.SelectedIndexChanged+=(s,e)=>{if(loading)return;bool wantBg=modeCombo.SelectedIndex==1;
    if(wantBg&&(target==IntPtr.Zero||!NativeInput.IsWindow(target))){MessageBox.Show(this,"后台模式需要先绑定目标窗口：\n请先在下方绑定，再切换输出模式。","提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);loading=true;modeCombo.SelectedIndex=0;loading=false;return;}
    native.Background=wantBg;native.BackgroundTarget=target;settings.BackgroundMode=wantBg;try{Store.Save(settings);}catch{}
    targetCheck.Enabled=!wantBg;if(wantBg)targetLocked=target!=IntPtr.Zero;else targetLocked=targetCheck.Checked&&target!=IntPtr.Zero;
    UpdateBackendUi();UpdateTargetUi();};
   targetLabel=Theme.Label("",16,92,900,30,targetTab,Theme.Accent,11,true);
   Theme.Label("绑定方式一：快速捕获 —— 点下面按钮后 3 秒内切到目标窗口。",16,136,700,26,targetTab,Theme.Text);
   Theme.Button("捕获目标窗口（3 秒）",16,168,200,34,targetTab,()=>{captureTicks=60;targetLocked=false;UpdateTargetUi("请切换到目标窗口…");});
   Theme.Label("绑定方式二：从正在运行的窗口列表中选择（等同任务管理器的应用清单）：",16,220,700,26,targetTab,Theme.Text);
   procSearch=new TextBox{Bounds=new Rectangle(16,252,220,28),BackColor=Theme.Field,ForeColor=Theme.Text,BorderStyle=BorderStyle.FixedSingle};targetTab.Controls.Add(procSearch);
   Theme.Button("搜索",244,252,60,28,targetTab,FillProcList);Theme.Button("刷新列表",312,252,90,28,targetTab,()=>{FillProcList();});
   procList=new ListView{Bounds=new Rectangle(16,288,900,300),View=View.Details,FullRowSelect=true,MultiSelect=false,HideSelection=false,BackColor=Theme.Panel,ForeColor=Theme.Text,BorderStyle=BorderStyle.None,Font=Theme.Font(9)};
   procList.Columns.Add("窗口标题",470);procList.Columns.Add("进程",220);procList.Columns.Add("PID",80);targetTab.Controls.Add(procList);
   procList.DoubleClick+=(s,e)=>BindSelected();
   Theme.Button("绑定选中的窗口",16,598,180,34,targetTab,BindSelected,Theme.Accent);
   Theme.Label("双击列表项也可绑定。绑定后：前台模式 → 按键发给该窗口（需在前台）；后台模式 → 直发该窗口消息（可不在前台）。\n目标以管理员运行时，本程序也需要管理员权限（“安全与驱动”页可提权）。绑定只在本次运行有效。",16,644,1100,44,targetTab,null,9);
   procSearch.TextChanged+=(s,e)=>FillProcList();
  }
  void BuildSecTab(){
   permLabel=Theme.Label("",16,12,700,30,secTab,Theme.Orange,11,true);
   elevCheck=new CheckBox{Text="每次启动自动请求管理员权限（弹出 Windows 确认；向管理员权限的游戏发键/收键必须以管理员运行）",Checked=settings.ElevateOnStart,ForeColor=Theme.Text,Bounds=new Rectangle(16,52,860,28)};secTab.Controls.Add(elevCheck);
   Theme.Button("立即以管理员身份重启",16,90,220,34,secTab,RestartAsAdmin,Theme.Orange);
   Theme.Label("提权后需重新绑定目标窗口（配置保留）。",250,94,500,26,secTab,null,9);
   Theme.Label("输入后端",16,150,80,28,secTab,Theme.Text);backendCombo=new ComboBox{Bounds=new Rectangle(100,148,260,30),DropDownStyle=ComboBoxStyle.DropDownList};backendCombo.Items.AddRange(new object[]{"标准输入 SendInput","Interception 驱动"});secTab.Controls.Add(backendCombo);
   Theme.Label("驱动键盘设备",16,192,100,28,secTab,Theme.Text);deviceCombo=new ComboBox{Bounds=new Rectangle(100,190,260,30),DropDownStyle=ComboBoxStyle.DropDownList};secTab.Controls.Add(deviceCombo);
   Theme.Label("驱动输出在硬件层注入，对部分过滤消息的程序更有效；驱动注入永远进入“前台焦点”窗口，无法后台定向。",380,150,760,44,secTab,null,9);
   Theme.Button("安装官方驱动",16,236,200,34,secTab,Install);
   Theme.Label("安装步骤：点安装 → 管理员确认 → 成功后手动重启电脑 → 回本页选择“Interception 驱动”。\n若系统阻止驱动：不要关闭安全启动 / 内存完整性来强行安装。卸载：Drivers 目录执行 install-interception.exe /uninstall。",16,280,1000,44,secTab,null,9);
   Theme.Label("程序未购买代码签名证书，可能显示“未知发布者”；不要为运行关闭杀毒或系统安全保护。\n本程序不联网、不上传、不登录、无自动更新；不提供反作弊绕过。请遵守目标程序与游戏的使用规则。",16,340,1000,44,secTab,Theme.Orange,9);
   Theme.Button("打开完整使用说明",16,400,200,34,secTab,Help);
   elevCheck.CheckedChanged+=(s,e)=>{settings.ElevateOnStart=elevCheck.Checked;try{Store.Save(settings);}catch{}};
   backendCombo.SelectedIndexChanged+=(s,e)=>{if(loading)return;int idx=backendCombo.SelectedIndex;if(idx==1&&!native.DriverReady){MessageBox.Show(this,"驱动未连接：请先安装驱动并重启电脑。","提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);loading=true;backendCombo.SelectedIndex=0;loading=false;return;}native.UseDriver=idx==1;UpdateBackendUi();};
   deviceCombo.SelectedIndexChanged+=(s,e)=>{if(loading)return;if(deviceCombo.SelectedIndex>=0)native.Device=native.Devices[deviceCombo.SelectedIndex];};
  }
  void BuildHelpTab(){
   var t=new TextBox{Bounds=new Rectangle(6,6,1150,590),Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,BackColor=Theme.Field,ForeColor=Theme.Text,BorderStyle=BorderStyle.None,Font=Theme.Font(10)};
   t.Text="【快速上手】\n"
    +"1. 「目标窗口」页绑定目标（快速捕获或从列表选择）。\n"
    +"2. 「流程」页编辑步骤：每步最多两个按键并行（点按/连点/长按），全部完成后等待，再下一步，末步回环。\n"
    +"3. 「连点器」页设置要一直连点的按键（默认 C 和 0，每 200ms 一次）——跟随启停键自动启停。\n"
    +"4. 左下「保存并应用流程」→ 点顶部「▶ 开始循环」或按启停键（默认 F8）。Pause 急停全部。\n\n"
    +"【键位】\n"
    +"· 启停键：点顶部大按钮录制（默认 F8）。\n"
    +"· Pause：固定紧急停止。\n"
    +"· 冲突保护：流程动作键、连点按键不能与启停键相同。\n\n"
    +"【输出模式】\n"
    +"· 前台焦点模式（默认）：按键发给当前前台窗口；切走即停（可选关闭保护）。\n"
    +"· 后台窗口模式（实验）：消息直发绑定的窗口，窗口不必在前台；只对读窗口消息的程序有效，现代游戏（DirectInput/RawInput）通常收不到。\n\n"
    +"【权限】\n"
    +"· 目标以管理员运行时，本程序必须也以管理员运行：勾选“每次启动自动请求管理员权限”或点“立即以管理员身份重启”。\n\n"
    +"【配置】\n"
    +"· 自动保存在 %LOCALAPPDATA%\\CycleFlow-v02\\profiles.json；「流程」页可导入 / 导出 .json 方案文件。\n"
    +"· 连点器、权限选项即改即存。";
   helpTab.Controls.Add(t);
   Theme.Button("打开完整使用说明（txt）",6,604,220,32,helpTab,Help);
  }
  void RecordClickerKey(Button b,bool second){BeginCapture();try{using(var d=new CaptureDialog(b.Text)){if(d.ShowDialog(this)==DialogResult.OK){b.Text=d.Result;ApplyClicker();}}}finally{EndCapture();}}
  void ApplyClicker(){if(loading)return;try{
   string k1=clicker1Key.Text,k2=clicker2Key.Text;double i1=(double)clicker1Interval.Value,i2=(double)clicker2Interval.Value,h1=(double)clicker1Hold.Value,h2=(double)clicker2Hold.Value;
   var g=Chord.Parse(draft.GlobalKey);var c1=Chord.Parse(k1);
   if(c1.Key==g.Key)throw new Exception("第一个连点按键不能与流程启停键相同。");
   bool en2=clicker2Check.Checked;var c2=en2?Chord.Parse(k2):null;
   if(c2!=null){if(c2.Key==g.Key)throw new Exception("第二个连点按键不能与流程启停键相同。");if(c2.Key==c1.Key)throw new Exception("两个连点按键不能相同。");}
   settings.ClickerKey=k1;settings.ClickerIntervalMs=i1;settings.ClickerMs=h1;
   settings.Clicker2Key=k2;settings.Clicker2IntervalMs=i2;settings.Clicker2Ms=h2;settings.Clicker2Enabled=en2;
   settings.NormalizeClicker(settings.Profiles);Store.Save(settings);
   clicker.Configure(Chord.Parse(settings.ClickerKey),1000.0/settings.ClickerIntervalMs,settings.ClickerMs);clicker2.Configure(Chord.Parse(settings.Clicker2Key),1000.0/settings.Clicker2IntervalMs,settings.Clicker2Ms);
   LoadClickerControls();UpdateClickerUi();
  }catch(Exception ex){Error(ex);LoadClickerControls();}}
  void LoadClickerControls(){loading=true;clickerCheck.Checked=settings.ClickerEnabled;clicker1Key.Text=settings.ClickerKey;clicker1Interval.Value=(decimal)settings.ClickerIntervalMs;clicker1Hold.Value=(decimal)settings.ClickerMs;clicker2Check.Checked=settings.Clicker2Enabled;clicker2Key.Text=settings.Clicker2Key;clicker2Interval.Value=(decimal)settings.Clicker2IntervalMs;clicker2Hold.Value=(decimal)settings.Clicker2Ms;SyncClicker2Enabled();loading=false;}
  void SyncClicker2Enabled(){bool v=clicker2Check.Checked;clicker2Key.Enabled=v;clicker2Interval.Enabled=v;clicker2Hold.Enabled=v;}
  void UpdateClickerUi(){if(clickerInfo==null)return;
   string keys=settings.ClickerKey+"·每"+settings.ClickerIntervalMs.ToString("0.#")+"ms"+(settings.Clicker2Enabled?" ＋ "+settings.Clicker2Key+"·每"+settings.Clicker2IntervalMs.ToString("0.#")+"ms":"");
   clickerInfo.Text=((clicker.On||clicker2.On)?"● 连点中：":"○ 连点待命：")+keys+(clicker.Error!=""||clicker2.Error!=""?"　出错已停止":"");
   clickerInfo.ForeColor=(clicker.Error!=""||clicker2.Error!="")?Theme.Red:(clicker.On||clicker2.On)?Theme.Green:Theme.Muted;
   if(clickerMini!=null){clickerMini.Text=(clicker.On||clicker2.On)?"● 连点中":"○ 待命";clickerMini.ForeColor=(clicker.On||clicker2.On)?Theme.Green:Theme.Muted;}
   SyncClicker2Enabled();}
  void UpdateBackendUi(){if(backendLabel==null)return;backendLabel.Text=native.Background?"● 后台 PostMessage":(native.UseDriver&&native.DriverReady?"● Interception 驱动输出":native.DriverReady?"● 标准输入（驱动可用）":"● 标准输入 · 无驱动");backendLabel.ForeColor=native.Background?Theme.Green:native.UseDriver&&native.DriverReady?Theme.Green:native.DriverReady?Theme.Green:Theme.Orange;
   if(backendCombo!=null){loading=true;backendCombo.SelectedIndex=native.UseDriver?1:0;deviceCombo.Items.Clear();foreach(int id in native.Devices)deviceCombo.Items.Add("键盘 #"+id);if(native.Devices.Count>0)deviceCombo.SelectedIndex=Math.Max(0,native.Devices.IndexOf(native.Device));deviceCombo.Enabled=native.UseDriver;loading=false;}}
  void UpdatePermUi(){if(permLabel==null)return;bool adm=NativeInput.IsElevated();permLabel.Text="本程序权限："+(adm?"管理员（可向管理员权限窗口发送按键）":"标准（无法向管理员权限的窗口发送或接收按键）");permLabel.ForeColor=adm?Theme.Green:Theme.Orange;}
  void FillProcList(){try{
   procCache=NativeInput.TopWindows();
   FillProcListFiltered();
  }catch(Exception ex){Error(ex);}}
  void FillProcListFiltered(){loading=true;procList.Items.Clear();string q=(procSearch.Text??"").Trim();
   foreach(var w in procCache){if(w.Pid==(uint)ownPid)continue;
    string pname;try{pname=Process.GetProcessById((int)w.Pid).ProcessName+".exe";}catch{pname="(受限)";}
    if(q!=""&&w.Title.ToLower().Contains(q.ToLower())==false&&pname.ToLower().Contains(q.ToLower())==false&&w.Pid.ToString()!=q)continue;
    var it=new ListViewItem(new[]{w.Title,pname,w.Pid.ToString()});it.Tag=w.H;procList.Items.Add(it);}
   loading=false;}
  void BindSelected(){if(procList.SelectedItems.Count==0){MessageBox.Show(this,"请先在列表中选择一个窗口。","提示",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
   var h=(IntPtr)procList.SelectedItems[0].Tag;target=h;native.BackgroundTarget=h;targetLocked=true;UpdateTargetUi();tabs.SelectedTab=flowTab;}
  void UpdateTargetUi(string hint){if(targetLabel==null)return;
   if(hint!=null){targetLabel.Text=hint;targetLabel.ForeColor=Theme.Orange;return;}
   if(target==IntPtr.Zero){targetLabel.Text="未绑定目标窗口（前台模式将发送到当时的前台窗口）";targetLabel.ForeColor=Theme.Muted;}
   else{uint pid=NativeInput.PidOf(target);string pname="";try{pname=Process.GetProcessById((int)pid).ProcessName+".exe";}catch{pname="(受限)";}
    targetLabel.Text="已绑定："+NativeInput.WindowTitle(target)+"　("+pname+", PID "+pid+")"+(native.Background?"　· 后台直发":"　· 前台模式");targetLabel.ForeColor=Theme.Accent;}}
  void UpdateTargetUi(){UpdateTargetUi(null);}
  void LoadTargetTabState(){loading=true;modeCombo.SelectedIndex=native.Background?1:0;loading=false;targetCheck.Enabled=!native.Background;targetCheck.Checked=targetLocked;}
  // —— 流程引擎与热键（逻辑不变） ——
  void Stop(){if(engine!=null)engine.Stop();if(clicker!=null)clicker.TurnOff();if(clicker2!=null)clicker2.TurnOff();}
  void RefreshHotkeys(){var list=new List<HotkeyWatch>();try{list.Add(new HotkeyWatch{Id=1,Chord=Chord.Parse(draft.GlobalKey)});}catch{}
   list.Add(new HotkeyWatch{Id=3,Chord=new Chord{Key=(int)Keys.Pause}});
   var old=watches;foreach(var w in list){if(old!=null)foreach(var o in old)if(o.Id==w.Id&&o.Chord.Key==w.Chord.Key&&o.Chord.Ctrl==w.Chord.Ctrl&&o.Chord.Alt==w.Chord.Alt&&o.Chord.Shift==w.Chord.Shift)w.Prev=o.Prev;}
   watches=list.ToArray();RegisterOSHotkeys();}
  void RegisterOSHotkeys(){if(preview||closing||!IsHandleCreated||watches==null)return;UnregisterOSHotkeys();hotkeyRegFail="";
   foreach(var w in watches){uint mod=(uint)((w.Chord.Ctrl?2:0)|(w.Chord.Alt?1:0)|(w.Chord.Shift?4:0))|0x4000u;w.Registered=NativeInput.RegisterHotKey(Handle,w.Id,mod,(uint)w.Chord.Key);if(!w.Registered)hotkeyRegFail+=(hotkeyRegFail==""?"":"、")+w.Chord.ToString();}}
  void UnregisterOSHotkeys(){if(preview||!IsHandleCreated||watches==null)return;foreach(var w in watches){if(w.Registered)NativeInput.UnregisterHotKey(Handle,w.Id);w.Registered=false;}}
  protected override void OnHandleCreated(EventArgs e){base.OnHandleCreated(e);RegisterOSHotkeys();}
  protected override void OnHandleDestroyed(EventArgs e){base.OnHandleDestroyed(e);UnregisterOSHotkeys();}
  protected override void WndProc(ref Message m){if(m.Msg==0x0312){if(!closing&&!capture)HandleHotkeyPress((int)m.WParam.ToInt64());m.Result=IntPtr.Zero;return;}base.WndProc(ref m);}
  void HandleHotkeyPress(int id){if(capture||closing)return;double now=clock.Elapsed.TotalMilliseconds;
   if(id==1){if(dirty||now-lastFlowHot<80)return;lastFlowHot=now;ToggleFlow(now);}
   else{if(now-lastPauseHot<80)return;lastPauseHot=now;engine.Stop();clicker.TurnOff();clicker2.TurnOff();wake.Set();}}
  void ToggleFlow(double now){bool run=engine.Read(now).Running;
   if(!run&&native.Background&&(target==IntPtr.Zero||!NativeInput.IsWindow(target))){MessageBox.Show(this,"后台模式需要先绑定目标窗口：\n「目标窗口」页 → 快速捕获或从列表选择。","无法开始",MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
   if(run){clicker.TurnOff();clicker2.TurnOff();engine.Stop();}else{if(settings.ClickerEnabled){clicker.TurnOn(now);clicker2.TurnOn(now);}engine.Toggle(now);}wake.Set();UpdateClickerUi();}
  void PollHotkeys(){var ws=watches;if(ws==null||capture||closing)return;bool cd=NativeInput.KeyPhysical(17),ad=NativeInput.KeyPhysical(18),sd=NativeInput.KeyPhysical(16);
   foreach(var w in ws){if(w.Registered)continue;bool down=cd==w.Chord.Ctrl&&ad==w.Chord.Alt&&sd==w.Chord.Shift&&NativeInput.KeyPhysical(w.Chord.Key);
    if(down&&!w.Prev){int id=w.Id;try{BeginInvoke((Action)(()=>HandleHotkeyPress(id)));}catch{}}
    w.Prev=down;}}
  void BeginCapture(){capture=true;native.Capture=true;UnregisterOSHotkeys();}
  void EndCapture(){capture=false;native.Capture=false;if(!closing)RefreshHotkeys();}
  // —— 流程编辑（逻辑不变） ——
  void Changed(){if(loading)return;Stop();dirty=true;saveState.Text="● 未保存 · 请保存后运行";saveState.ForeColor=Theme.Orange;}
  void RefreshSchemes(){loading=true;schemes.Items.Clear();foreach(var p in settings.Profiles)schemes.Items.Add(p.Name);schemes.SelectedIndex=settings.Selected;loading=false;}
  string KeysText(Step s){return string.Join(" + ",new[]{s.A.Enabled?s.A.Key:null,s.B.Enabled?s.B.Key:null}.Where(x=>x!=null).ToArray());}
  void UpdateItem(int i){var s=draft.Steps[i];list.Items[i].Text=(i+1).ToString("00")+"  "+s.Name;list.Items[i].SubItems[1].Text=KeysText(s);list.Items[i].SubItems[2].Text=(s.LengthMs/1000).ToString("0.###")+"s";}
  void Rebuild(int pick){loading=true;list.Items.Clear();foreach(var s in draft.Steps){var it=new ListViewItem(new[]{"",KeysText(s),(s.LengthMs/1000).ToString("0.###")+"s"}){Checked=s.Enabled,ImageIndex=0};list.Items.Add(it);UpdateItem(list.Items.Count-1);}selected=Math.Max(0,Math.Min(pick,draft.Steps.Count-1));list.Items[selected].Selected=true;list.EnsureVisible(selected);hotkey.Text=draft.GlobalKey;loading=false;LoadEditor();saveState.Text=dirty?"● 未保存 · 请保存后运行":"✓ 已保存";saveState.ForeColor=dirty?Theme.Orange:Theme.Green;}
  void LoadEditor(){if(selected<0)return;loading=true;var s=draft.Steps[selected];editorTitle.Text="步骤 "+(selected+1).ToString("00")+"  / 编辑";stepName.Text=s.Name;stepEnabled.Checked=s.Enabled;actionA.LoadSpec(s.A);actionB.LoadSpec(s.B);wait.Value=(decimal)s.WaitSeconds;loading=false;}
  void EditorChanged(){if(loading||selected<0)return;var s=draft.Steps[selected];s.Name=stepName.Text;s.Enabled=stepEnabled.Checked;s.A=actionA.Read();s.B=actionB.Read();s.WaitSeconds=(double)wait.Value;bool old=loading;loading=true;list.Items[selected].Checked=s.Enabled;UpdateItem(selected);loading=old;Changed();}
  void Add(){Stop();draft.Steps.Add(new Step{Name="新步骤",A=new ActionSpec{Mode="tap"}});Changed();Rebuild(draft.Steps.Count-1);}
  void CopyStep(){if(selected<0)return;Stop();var s=draft.Steps[selected].Clone();s.Name+=" 副本";draft.Steps.Insert(selected+1,s);Changed();Rebuild(selected+1);}
  void Delete(){if(draft.Steps.Count<=1){MessageBox.Show(this,"至少保留一个步骤。");return;}Stop();draft.Steps.RemoveAt(selected);Changed();Rebuild(selected);}
  void MoveStep(int d){int n=selected+d;if(n<0||n>=draft.Steps.Count)return;Stop();var s=draft.Steps[selected];draft.Steps.RemoveAt(selected);draft.Steps.Insert(n,s);Changed();Rebuild(n);}
  void RecordAction(Button b,ActionEditor a){Stop();BeginCapture();try{using(var dlg=new CaptureDialog(b.Text)){if(dlg.ShowDialog(this)==DialogResult.OK){b.Text=dlg.Result;a.Recorded();EditorChanged();}}}finally{EndCapture();}}
  void RecordHotkey(){Stop();BeginCapture();try{using(var dlg=new CaptureDialog(draft.GlobalKey)){if(dlg.ShowDialog(this)==DialogResult.OK){draft.GlobalKey=dlg.Result;hotkey.Text=dlg.Result;Changed();}}}finally{EndCapture();}}
  void Save(){Stop();try{draft.Validate();var gc=Chord.Parse(draft.GlobalKey);
   if(Chord.Parse(settings.ClickerKey).Key==gc.Key)throw new Exception("连点器按键不能与流程启停键相同，会互相干扰。");
   if(settings.Clicker2Enabled&&Chord.Parse(settings.Clicker2Key).Key==gc.Key)throw new Exception("连点器按键不能与流程启停键相同，会互相干扰。");
   var old=settings.Profiles[settings.Selected];settings.Profiles[settings.Selected]=draft.Clone();try{Store.Save(settings);}catch{settings.Profiles[settings.Selected]=old;throw;}engine.Apply(draft);dirty=false;RefreshHotkeys();saveState.Text="✓ 已保存 · 可按 "+draft.GlobalKey+" 开始";saveState.ForeColor=Theme.Green;}catch(Exception ex){Error(ex);}}
  bool Discard(){if(!dirty)return true;Stop();var r=MessageBox.Show(this,"流程有未保存修改。\n是：保存；否：放弃；取消：返回。","未保存",MessageBoxButtons.YesNoCancel);if(r==DialogResult.Cancel)return false;if(r==DialogResult.Yes){Save();return !dirty;}return true;}
  void Toggle(){if(dirty){MessageBox.Show(this,"请先保存流程，再开始执行。");return;}
   if(!warnedElevated&&!engine.Read(clock.Elapsed.TotalMilliseconds).Running&&!NativeInput.IsElevated()&&NativeInput.ForegroundLikelyElevated()){warnedElevated=true;
    MessageBox.Show(this,"当前前台窗口可能以管理员权限运行，普通权限的本程序可能无法向其发送按键，也可能收不到启停键。\n可在「安全与驱动」页开启自动提权或立即以管理员重启。","权限提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
   ToggleFlow(clock.Elapsed.TotalMilliseconds);}
  // —— 方案管理与导入导出（逻辑不变） ——
  string NameDialog(string initial){using(var f=new Form{Text="流程名称",Size=new Size(360,160),StartPosition=FormStartPosition.CenterParent,BackColor=Theme.Panel,Font=Theme.Font(),FormBorderStyle=FormBorderStyle.FixedDialog}){var t=new TextBox{Text=initial,MaxLength=40,BackColor=Theme.Field,ForeColor=Theme.Text,Bounds=new Rectangle(18,18,308,30)};f.Controls.Add(t);Theme.Button("确定",220,63,106,31,f,()=>f.DialogResult=DialogResult.OK,Theme.Accent);return f.ShowDialog(this)==DialogResult.OK?t.Text.Trim():null;}}
  void Manage(string mode){Stop();if(!Discard())return;BeginCapture();try{if(mode=="delete"){if(settings.Profiles.Count<2){MessageBox.Show(this,"至少保留一个方案。");return;}if(MessageBox.Show(this,"删除当前流程？","确认",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;settings.Profiles.RemoveAt(settings.Selected);settings.Selected=0;}else{string n=NameDialog(mode=="new"?"新流程":settings.Profiles[settings.Selected].Name+(mode=="copy"?" 副本":""));if(string.IsNullOrWhiteSpace(n))return;if(settings.Profiles.Where((x,i)=>mode!="rename"||i!=settings.Selected).Any(x=>x.Name==n)){MessageBox.Show(this,"名称已存在。");return;}if(mode=="rename")settings.Profiles[settings.Selected].Name=n;else{var p=mode=="new"?new Profile():settings.Profiles[settings.Selected].Clone();p.Name=n;settings.Profiles.Add(p);settings.Selected=settings.Profiles.Count-1;}}draft=settings.Profiles[settings.Selected].Clone();dirty=false;RefreshSchemes();Rebuild(0);engine.Apply(draft);RefreshHotkeys();hotkey.Text=draft.GlobalKey;Persist();}finally{EndCapture();}}
  string FileNameSafe(string name){string n=string.IsNullOrWhiteSpace(name)?"方案":name;foreach(char c in Path.GetInvalidFileNameChars())n=n.Replace(c,'_');return n;}
  void ExportProfile(){BeginCapture();try{using(var d=new SaveFileDialog{Filter="CycleFlow 方案 (*.json)|*.json|所有文件 (*.*)|*.*",Title="导出当前方案",FileName=FileNameSafe(draft.Name)+".json"}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   try{draft.Validate();File.WriteAllText(d.FileName,Store.EncodeProfiles(new List<Profile>{draft.Clone()}));MessageBox.Show(this,"已导出到：\n"+d.FileName,"导出完成",MessageBoxButtons.OK,MessageBoxIcon.Information);}catch(Exception ex){Error(ex);}
  }}finally{EndCapture();}}
  void ImportProfiles(){BeginCapture();try{using(var d=new OpenFileDialog{Filter="CycleFlow 方案 (*.json)|*.json|所有文件 (*.*)|*.*",Title="导入方案"}){
   if(d.ShowDialog(this)!=DialogResult.OK)return;
   try{var list=Store.DecodeProfiles(File.ReadAllText(d.FileName));if(list.Count==0)throw new Exception("文件中没有方案。");
    foreach(var p in list){p.Validate();string baseName=p.Name;int n=1;while(settings.Profiles.Any(x=>x.Name==p.Name))p.Name=baseName+" ("+(++n)+")";settings.Profiles.Add(p);}
    settings.NormalizeClicker(settings.Profiles);Store.Save(settings);Stop();
    settings.Selected=settings.Profiles.Count-1;draft=settings.Profiles[settings.Selected].Clone();dirty=false;
    RefreshSchemes();Rebuild(0);engine.Apply(draft);RefreshHotkeys();hotkey.Text=draft.GlobalKey;
    clicker.Configure(Chord.Parse(settings.ClickerKey),1000.0/settings.ClickerIntervalMs,settings.ClickerMs);clicker2.Configure(Chord.Parse(settings.Clicker2Key),1000.0/settings.Clicker2IntervalMs,settings.Clicker2Ms);LoadClickerControls();UpdateClickerUi();
    MessageBox.Show(this,"已导入 "+list.Count+" 个方案，当前已切换到“"+draft.Name+"”。","导入完成",MessageBoxButtons.OK,MessageBoxIcon.Information);
   }catch(Exception ex){Error(ex);}
  }}finally{EndCapture();}}
  // —— 权限与驱动 ——
  void RestartAsAdmin(){if(MessageBox.Show(this,"将以管理员权限重新启动 CycleFlow。\n配置自动保留，重启后需重新绑定目标窗口。是否继续？","管理员重启",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
   try{string exe=Process.GetCurrentProcess().MainModule.FileName;if(string.IsNullOrEmpty(exe))throw new Exception("无法定位程序文件。");
    Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,Verb="runas"});adminRestart=true;Close();}catch(Exception ex){Error(ex);}}
  void Install(){if(MessageBox.Show(this,"安装系统驱动需要管理员授权，成功后必须手动重启。\n不要为安装关闭系统安全保护。是否继续？","驱动安装",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;try{string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Drivers","install-interception.exe");var proc=Process.Start(new ProcessStartInfo(p,"/install"){UseShellExecute=true,Verb="runas",WorkingDirectory=Path.GetDirectoryName(p)});ThreadPool.QueueUserWorkItem(o=>{proc.WaitForExit();int exit=proc.ExitCode;proc.Dispose();if(!closing)BeginInvoke((Action)(()=>MessageBox.Show(this,"安装程序退出码："+exit+"。请核对安装结果；成功后手动重启电脑，再回本页选择驱动。")));});}catch(Exception ex){Error(ex);}}
  void Help(){Stop();string p=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"使用说明.txt");if(File.Exists(p))Process.Start(new ProcessStartInfo(p){UseShellExecute=true});else MessageBox.Show(this,"完整说明随包提供（使用说明.txt）。");}
  void Persist(){try{Store.Save(settings);}catch(Exception ex){Error(ex);}}
  void Error(Exception ex){Store.Log(ex);MessageBox.Show(this,ex.Message,"操作未完成",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
  // —— 调度线程与状态刷新 ——
  void Work(){while(!closing){var s=engine.Read(clock.Elapsed.TotalMilliseconds);bool cOn=clicker.On||clicker2.On;
   if((s.Running||cOn)&&targetLocked&&(native.Background?!NativeInput.IsWindow(target):(NativeInput.GetForegroundWindow()!=target||!NativeInput.IsWindow(target)))){engine.Stop();clicker.TurnOff();clicker2.TurnOff();}
   PollHotkeys();clicker.Tick(clock.Elapsed.TotalMilliseconds);clicker2.Tick(clock.Elapsed.TotalMilliseconds);engine.Tick(clock.Elapsed.TotalMilliseconds);
   if(s.Running||cOn)Thread.Sleep(1);else wake.WaitOne(20);}}
  void RefreshState(){if(captureTicks>0){captureTicks--;if(captureTicks==0){target=NativeInput.GetForegroundWindow();native.BackgroundTarget=target;targetLocked=true;UpdateTargetUi();}}
   var s=engine.Read(clock.Elapsed.TotalMilliseconds);run.Text=s.Running?"■ 停止流程":"▶ 开始循环";run.BackColor=s.Running?Color.FromArgb(24,80,65):Theme.Accent;
   bool cOn=clicker.On||clicker2.On;
   string title=s.Running?"● "+(s.Index+1).ToString("00")+" "+draft.Steps[s.Index].Name:"● 已停止"+(cOn?" · 连点中":"");
   string desc=s.Running?(s.Waiting?"等待 ":"动作 ")+s.Remaining.ToString("0.0")+"s  ·  完成 "+s.Loops+" 轮":"启停键开始 / 停止；Pause 急停";
   if(cOn)desc+=" ｜ 连点 "+clicker.Describe()+(settings.Clicker2Enabled&&clicker2.On?" ＋ "+clicker2.Describe():"");
   state.Text=title;state.ForeColor=s.Running||cOn?Theme.Green:Theme.Text;detail.Text=desc;floating.UpdateState(title,desc,s.Running||cOn);
   UpdateClickerUi();
   for(int i=0;i<list.Items.Count;i++){list.Items[i].ForeColor=!draft.Steps[i].Enabled?Theme.Muted:s.Running&&s.Index==i?Theme.Green:Theme.Text;}
   string bgTitle="";if(native.Background&&target!=IntPtr.Zero)bgTitle=NativeInput.WindowTitle(target);
   footer.Text=(native.Background?"POSTMSG·后台":(native.UseDriver&&native.DriverReady?"INTERCEPTION":"SENDINPUT"))+"  /  "+(native.Background?"后台："+(bgTitle==""?"未命名窗口":bgTitle):(targetLocked?"目标已绑定":"前台模式"))+"  /  调度 "+s.Sent+" 次"
    +(hotkeyRegFail!=""?"  /  热键被占用："+hotkeyRegFail:"")
    +(native.HookError!=""?"  /  钩子异常："+native.HookError:"")
    +(clicker.Error!=""?"  /  连点器："+clicker.Error:"")
    +(clicker2.Error!=""?"  /  连点器2："+clicker2.Error:"")
    +(captureTicks>0?"  /  请切换目标窗口："+Math.Ceiling(captureTicks/20.0)+"秒":"")+(s.Error!=""?"  /  "+s.Error:"");
   bool any=s.Running||cOn;if(any!=previousRunning){bool starting=any;if(settings.Sound)ThreadPool.QueueUserWorkItem(o=>{try{Console.Beep(starting?988:494,starting?140:200);}catch{try{SystemSounds.Beep.Play();}catch{}}});previousRunning=any;}
  }
 }
 public static class Program {
  [STAThread]public static int Main(string[] args){if(args.Contains("--selftest"))return Tests.Run();if(Environment.OSVersion.Platform!=PlatformID.Win32NT&&!args.Contains("--preview"))return 1;
   if(!args.Contains("--preview")){try{var boot=Store.Load();if(boot.ElevateOnStart&&!NativeInput.IsElevated()){string exe=Process.GetCurrentProcess().MainModule.FileName;Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,Verb="runas"});return 0;}}catch{MessageBox.Show("未能以管理员权限启动，本次将以标准权限运行。","提示",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
   bool created=false;Mutex mutex=null;
   for(int i=0;i<50&&!created;i++){if(mutex!=null)mutex.Dispose();mutex=new Mutex(false,"Local\\CycleFlow-v02");try{created=mutex.WaitOne(TimeSpan.Zero);}catch(AbandonedMutexException){created=true;}if(!created)Thread.Sleep(100);}
   if(!created){MessageBox.Show("流程工具已经运行。");return 0;}
   using(mutex){
#if NET10_0_OR_GREATER
   Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Application.ThreadException+=(s,e)=>{Store.Log(e.Exception);MessageBox.Show(e.Exception.Message,"运行错误");Application.Exit();};
   try{using(var f=new MainForm(args.Contains("--preview")))Application.Run(f);return 0;}catch(Exception ex){Store.Log(ex);MessageBox.Show(ex.ToString(),"启动失败");return 1;}
  }}
 }
}
