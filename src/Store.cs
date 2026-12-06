using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
#if NET10_0_OR_GREATER
using System.Text.Json;
#else
using System.Web.Script.Serialization;
#endif

namespace CycleTool {
 public sealed class Settings {
  public List<Profile> Profiles{get;set;} public int Selected{get;set;}
  public bool Float{get;set;} public bool Sound{get;set;} public int FloatX{get;set;} public int FloatY{get;set;}
  public string[] Sounds{get;set;}
  public string ClickerKey{get;set;} public string ClickerHotkey{get;set;} public double ClickerHz{get;set;} public double ClickerMs{get;set;}
  public Settings(){Profiles=new List<Profile>{new Profile()};Selected=0;Float=true;Sound=true;FloatX=50;FloatY=80;Sounds=new string[4];ClickerKey="C";ClickerHotkey="F9";ClickerHz=10;ClickerMs=50;}
  static bool ValidKey(string s){try{Chord.Parse(s);return true;}catch{return false;}}
  public void NormalizeClicker(List<Profile> profiles){
   if(double.IsNaN(ClickerHz)||double.IsInfinity(ClickerHz)||ClickerHz<1||ClickerHz>500)ClickerHz=10;
   if(double.IsNaN(ClickerMs)||double.IsInfinity(ClickerMs)||ClickerMs<1||ClickerMs>5000)ClickerMs=50;
   ClickerMs=Math.Min(ClickerMs,500.0/ClickerHz);
   if(!ValidKey(ClickerKey))ClickerKey="C";if(!ValidKey(ClickerHotkey))ClickerHotkey="F9";
   if(profiles!=null){var g=new List<int>();foreach(var p in profiles){if(p==null||string.IsNullOrWhiteSpace(p.GlobalKey))continue;try{g.Add(Chord.Parse(p.GlobalKey).Key);}catch{}}
    try{if(g.Contains(Chord.Parse(ClickerHotkey).Key))ClickerHotkey="F9";}catch{}
    try{if(g.Contains(Chord.Parse(ClickerKey).Key)||Chord.Parse(ClickerKey).Key==Chord.Parse(ClickerHotkey).Key)ClickerKey="C";}catch{}}}
 }
 public static class Store {
  public static readonly string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"CycleFlow-v02");
  public static readonly string FilePath=Path.Combine(Root,"profiles.json");
  public static string LoadWarning="";
  #if NET10_0_OR_GREATER
  static Settings Decode(string text){return JsonSerializer.Deserialize<Settings>(text);}
  static string Encode(Settings s){return JsonSerializer.Serialize(s,new JsonSerializerOptions{WriteIndented=true});}
#else
  static readonly JavaScriptSerializer Json=new JavaScriptSerializer{MaxJsonLength=1024*1024};
  static Settings Decode(string text){return Json.Deserialize<Settings>(text);}
  static string Encode(Settings s){return Json.Serialize(s);}
#endif
  public static Settings Load(){
   if(!File.Exists(FilePath))return new Settings();
   try{
    if(new FileInfo(FilePath).Length>1024*1024)throw new Exception("配置文件超过 1MB 限制");
    var s=Decode(File.ReadAllText(FilePath,Encoding.UTF8));
    if(s==null||s.Profiles==null||s.Profiles.Count==0)throw new Exception("配置为空");
    foreach(var p in s.Profiles)p.Validate();
    s.Selected=Math.Max(0,Math.Min(s.Selected,s.Profiles.Count-1));if(s.Sounds==null||s.Sounds.Length!=4)s.Sounds=new string[4];s.NormalizeClicker(s.Profiles);return s;
   }catch(Exception ex){
    string backup=FilePath+".invalid-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");
    try{File.Copy(FilePath,backup,true);}catch{}
    LoadWarning="配置无法读取，已尝试备份原文件并载入默认方案。\n"+ex.Message;return new Settings();
   }
  }
  public static void Save(Settings s){
   Directory.CreateDirectory(Root);string temp=FilePath+".tmp";
   File.WriteAllText(temp,Encode(s),new UTF8Encoding(false));
   if(File.Exists(FilePath))File.Replace(temp,FilePath,FilePath+".bak");else File.Move(temp,FilePath);
  }
  public static void Log(Exception ex){try{Directory.CreateDirectory(Root);File.AppendAllText(Path.Combine(Root,"error.log"),DateTime.Now.ToString("s")+" "+ex+Environment.NewLine);}catch{}}
 }
}
