using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Threading;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace CycleTool {
 public sealed class NativeInput : IFlowOutput, IDisposable {
  const uint Tag=0x4359434C;
  readonly object gate=new object(); readonly ConcurrentDictionary<int,byte> physical=new ConcurrentDictionary<int,byte>();
  readonly List<int> owned=new List<int>(); readonly HashSet<int> swallowed=new HashSet<int>();
  IntPtr hook,context; HookProc callback; Thread hookThread;uint hookThreadId; public Func<int,bool,bool,bool,bool> OnKey;
  public bool DriverReady {get;private set;} public bool UseDriver {get;set;} public int Device {get;set;}
  public List<int> Devices=new List<int>(); public string DriverError=""; public string HookError=""; public bool Capture;
  public bool Background{get;set;} public IntPtr BackgroundTarget{get;set;}
  public NativeInput(bool preview){Device=1;if(preview)return;
   try{context=interception_create_context();if(context!=IntPtr.Zero){
    IntPtr buffer=Marshal.AllocHGlobal(2048);try{for(int i=1;i<=10;i++)if(interception_get_hardware_id(context,i,buffer,2048)>0)Devices.Add(i);}finally{Marshal.FreeHGlobal(buffer);}
    DriverReady=Devices.Count>0;if(DriverReady)Device=Devices[0];
   }}catch(Exception ex){DriverError=ex.Message;}
   UseDriver=DriverReady;
   Exception hookError=null;using(var ready=new ManualResetEvent(false)){
    hookThread=new Thread(()=>{try{hookThreadId=GetCurrentThreadId();callback=Hook;hook=SetWindowsHookEx(13,callback,GetModuleHandle(null),0);if(hook==IntPtr.Zero)throw new Exception("无法注册全局键盘钩子："+Marshal.GetLastWin32Error());}catch(Exception ex){hookError=ex;}finally{ready.Set();}if(hookError==null)Application.Run();}){IsBackground=true,Name="Keyboard hook pump"};
    hookThread.SetApartmentState(ApartmentState.STA);hookThread.Start();ready.WaitOne();
   }if(hookError!=null)HookError=hookError.Message;
  }
  bool RemovePhysical(int key){byte ignored;return physical.TryRemove(key,out ignored);}

  bool Pressed(int k){return physical.ContainsKey(k);}
  bool Ctrl(){return Pressed(17)||Pressed(162)||Pressed(163);}
  bool Alt(){return Pressed(18)||Pressed(164)||Pressed(165);}
  bool Shift(){return Pressed(16)||Pressed(160)||Pressed(161);}
  IntPtr Hook(int code,IntPtr wp,IntPtr lp){
   if(code>=0){
    var d=(HookData)Marshal.PtrToStructure(lp,typeof(HookData));
    if((d.flags&0x12)==0&&d.extra.ToUInt64()!=Tag){
     int msg=wp.ToInt32(),key=(int)d.vk;
     bool down=msg==0x100||msg==0x104,up=msg==0x101||msg==0x105;
     if(down||up){bool first=false,ctrl,alt,shift,consume=false;
      if(down)first=physical.TryAdd(key,0);else RemovePhysical(key);ctrl=Ctrl();alt=Alt();shift=Shift();if(up)consume=swallowed.Remove(key);else consume=swallowed.Contains(key);
      if(down&&first&&!Capture&&OnKey!=null){try{consume=OnKey(key,ctrl,alt,shift)||consume;}catch{consume=false;}}
      if(down&&consume)swallowed.Add(key);
      if(consume)return (IntPtr)1;
     }
    }
   }
   return CallNextHookEx(hook,code,wp,lp);
  }
  readonly Dictionary<int,List<int>> lanes=new Dictionary<int,List<int>>();
  public void Down(int lane,Chord c){lock(gate){
   if(Background){Up(lane);var bl=new List<int>();lanes[lane]=bl;
    try{if(c.Ctrl)PostKey(bl,17,true);if(c.Alt)PostKey(bl,18,true);if(c.Shift)PostKey(bl,16,true);PostKey(bl,c.Key,true);}catch{try{Up(lane);}catch{}throw;}
    return;}
   Up(lane);if(physical.ContainsKey(c.Key))return;
   var list=new List<int>();lanes[lane]=list;
   try{if(c.Ctrl&&!Ctrl())Acquire(list,162);if(c.Alt&&!Alt())Acquire(list,164);if(c.Shift&&!Shift())Acquire(list,160);Acquire(list,c.Key);}catch{try{Up(lane);}catch{}throw;}
  }}
  void Acquire(List<int> list,int key){list.Add(key);if(owned.Contains(key))return;owned.Add(key);Send(key,false);}
  public void Up(int lane){lock(gate){
   if(Background){List<int> bl;if(!lanes.TryGetValue(lane,out bl))return;lanes.Remove(lane);Exception bf=null;
    for(int i=bl.Count-1;i>=0;i--){try{PostKey(bl,bl[i],false);}catch(Exception ex){bf=ex;}}if(bf!=null)throw bf;return;}
   List<int> list;if(!lanes.TryGetValue(lane,out list)){RetryOrphans();return;}lanes.Remove(lane);Exception failure=null;
   for(int i=list.Count-1;i>=0;i--){int key=list[i];bool shared=false;foreach(var other in lanes.Values)if(other.Contains(key))shared=true;
    if(!shared){try{if(!physical.ContainsKey(key))Send(key,true);owned.Remove(key);}catch(Exception ex){failure=ex;}}
   }try{RetryOrphans();}catch(Exception ex){failure=ex;}if(failure!=null)throw failure;
  }}
  void RetryOrphans(){for(int i=owned.Count-1;i>=0;i--){int key=owned[i];bool shared=false;foreach(var other in lanes.Values)if(other.Contains(key))shared=true;if(!shared){if(!physical.ContainsKey(key))Send(key,true);owned.RemoveAt(i);}}}
  public void Up(){lock(gate){Exception failure=null;foreach(int lane in new List<int>(lanes.Keys))try{Up(lane);}catch(Exception ex){failure=ex;}for(int i=owned.Count-1;i>=0;i--)try{if(!physical.ContainsKey(owned[i]))Send(owned[i],true);owned.RemoveAt(i);}catch(Exception ex){failure=ex;}if(failure!=null)throw failure;}}
  void PostKey(List<int> list,int key,bool down){if(down)list.Add(key);PostWin(key,down);}
  void PostWin(int key,bool down){
   IntPtr t=BackgroundTarget;if(t==IntPtr.Zero||!IsWindow(t))throw new Exception("后台目标窗口已关闭或未绑定。");
   uint sc=MapVirtualKey((uint)key,4);if(sc==0)throw new Exception("无法转换按键扫描码。");
   uint lp=(sc<<16)|(((sc&0xFF00)==0xE000)?0x1000000u:0u)|(down?1u:0xC0000001u);
   if(!PostMessage(t,down?0x100u:0x101u,(IntPtr)key,(IntPtr)lp))throw new Exception("后台消息发送失败（PostMessage）。");
  }
  void Send(int key,bool up){
   uint sc=MapVirtualKey((uint)key,4); bool extended=(sc&0xFF00)==0xE000;
   if(UseDriver&&DriverReady){
    var stroke=new Stroke{code=(ushort)(sc&255),state=(ushort)((up?1:0)|(extended?2:0)),information=Tag};
    if(stroke.code==0||interception_send(context,Device,ref stroke,1)!=1)throw new Exception("驱动输出失败。已停止，请检查键盘设备或重新启动程序。");
   }else{
    var input=new INPUT{type=1};input.data.ki=new KEYBDINPUT{wVk=0,wScan=(ushort)(sc&255),dwFlags=8u|(extended?1u:0u)|(up?2u:0u),dwExtraInfo=new UIntPtr(Tag)};
    if(sc==0)throw new Exception("无法转换按键扫描码。");
    if(SendInput(1,new INPUT[]{input},Marshal.SizeOf(typeof(INPUT)))!=1)throw new Exception("标准输入失败；请检查目标程序权限是否高于本软件。");
   }
  }
  public void Dispose(){try{Up();}catch{}if(hook!=IntPtr.Zero){UnhookWindowsHookEx(hook);hook=IntPtr.Zero;}if(hookThread!=null){PostThreadMessage(hookThreadId,0x12,IntPtr.Zero,IntPtr.Zero);hookThread.Join(2000);}if(context!=IntPtr.Zero){interception_destroy_context(context);context=IntPtr.Zero;}}
  [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
  [DllImport("user32.dll")] static extern bool PostThreadMessage(uint thread,uint message,IntPtr w,IntPtr l);
  delegate IntPtr HookProc(int n,IntPtr wp,IntPtr lp);
  [StructLayout(LayoutKind.Sequential)] struct HookData{public uint vk,scan,flags,time;public UIntPtr extra;}
  [StructLayout(LayoutKind.Sequential)] struct Stroke{public ushort code,state;public uint information;}
  [StructLayout(LayoutKind.Sequential)] struct INPUT{public uint type;public InputUnion data;}
  [StructLayout(LayoutKind.Explicit)] struct InputUnion{[FieldOffset(0)]public KEYBDINPUT ki;[FieldOffset(0)]public MOUSEINPUT mi;}
  [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT{public ushort wVk,wScan;public uint dwFlags,time;public UIntPtr dwExtraInfo;}
  [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT{public int dx,dy;public uint data,flags,time;public UIntPtr extra;}
  [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint n,INPUT[] inputs,int size);
  [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code,uint type);
  [DllImport("user32.dll",SetLastError=true)] static extern IntPtr SetWindowsHookEx(int id,HookProc cb,IntPtr module,uint thread);
  [DllImport("user32.dll",SetLastError=true)] static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
  [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
  [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h,int n,IntPtr w,IntPtr l);
  [DllImport("kernel32.dll",CharSet=CharSet.Auto)] static extern IntPtr GetModuleHandle(string name);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll",CharSet=CharSet.Unicode)] public static extern int GetWindowText(IntPtr h,System.Text.StringBuilder s,int max);
  [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
  [DllImport("winmm.dll")] public static extern uint timeBeginPeriod(uint n);
  [DllImport("winmm.dll")] public static extern uint timeEndPeriod(uint n);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)] static extern IntPtr interception_create_context();
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)] static extern void interception_destroy_context(IntPtr c);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)] static extern uint interception_get_hardware_id(IntPtr c,int device,IntPtr buffer,uint size);
  [DllImport("interception.dll",CallingConvention=CallingConvention.Cdecl)] static extern int interception_send(IntPtr c,int device,ref Stroke stroke,uint count);
  [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
  [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr hWnd,int id,uint fsModifiers,uint vk);
  [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hWnd,int id);
  [DllImport("kernel32.dll")] static extern uint GetCurrentProcessId();
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr hWnd,out uint pid);
  delegate bool EnumProc(IntPtr h,IntPtr l);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb,IntPtr l);
  [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")] static extern int GetWindowTextLength(IntPtr h);
  public static uint PidOf(IntPtr h){uint p;if(GetWindowThreadProcessId(h,out p)==0)return 0;return p;}
  public static string WindowTitle(IntPtr h){var sb=new System.Text.StringBuilder(256);GetWindowText(h,sb,256);return sb.ToString();}
  public sealed class WinInfo{public IntPtr H;public string Title;public uint Pid;}
  public static List<WinInfo> TopWindows(){
   var list=new List<WinInfo>();
   try{EnumWindows((h,l)=>{if(!IsWindowVisible(h))return true;if(GetWindowTextLength(h)<=0)return true;uint pid;if(GetWindowThreadProcessId(h,out pid)==0||pid==0)return true;
    var sb=new System.Text.StringBuilder(256);GetWindowText(h,sb,256);list.Add(new WinInfo{H=h,Title=sb.ToString(),Pid=pid});return true;},IntPtr.Zero);}catch{}
   return list;}
  [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr OpenProcess(uint access,bool inherit,uint pid);
  [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
  [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
  [DllImport("advapi32.dll",SetLastError=true)] static extern bool GetTokenInformation(IntPtr token,int info,out uint value,int length,out int returned);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  public static bool KeyPhysical(int vk){return (GetAsyncKeyState(vk)&0x8000)!=0;}
  public static bool IsElevated(){IntPtr t;if(!OpenProcessToken(GetCurrentProcess(),0x0008,out t))return false;try{int r;uint v;return GetTokenInformation(t,20,out v,4,out r)&&v!=0;}catch{return false;}finally{CloseHandle(t);}}
  public static bool ForegroundLikelyElevated(){try{uint pid;IntPtr w=GetForegroundWindow();if(w==IntPtr.Zero||GetWindowThreadProcessId(w,out pid)==0||pid==0)return false;if(pid==GetCurrentProcessId())return false;
   IntPtr p=OpenProcess(0x0400,false,pid);if(p==IntPtr.Zero)return Marshal.GetLastWin32Error()==5;CloseHandle(p);return false;}catch{return false;}}
 }
}
