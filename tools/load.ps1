Add-Type -TypeDefinition @'
using System;using System.IO;using System.Linq;using System.Reflection;using System.Runtime.Loader;
public class Ctx:AssemblyLoadContext{ static string[] D={@"C:\Game\steam\steamapps\common\Hollow Knight Silksong\Hollow Knight Silksong_Data\Managed",@"C:\Game\steam\steamapps\common\Hollow Knight Silksong\BepInEx\core"};
 protected override Assembly Load(AssemblyName n){ if(n.Name=="mscorlib"||n.Name=="netstandard"||n.Name.StartsWith("System"))return null; foreach(var d in D){var p=Path.Combine(d,n.Name+".dll"); if(File.Exists(p))return LoadFromAssemblyPath(p);} return null;}
 public static void Run(string f){ var a=new Ctx().LoadFromStream(new MemoryStream(File.ReadAllBytes(f))); try{Console.WriteLine("类型 "+a.GetTypes().Length+" 个全部可加载");}catch(ReflectionTypeLoadException e){foreach(var x in e.LoaderExceptions.Take(6))Console.WriteLine(x.Message);}
  var B=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance; var d=a.GetType("SilksongFishing.AtlasData"); var r=d.GetMethod("Get",B).Invoke(null,new object[]{"Reelbug Spindle"}); var all=(System.Collections.IDictionary)d.GetField("records",B).GetValue(null); int n=0; foreach(var v in all.Values) if((bool)v.GetType().GetProperty("LavaOnly",B).GetValue(v))n++; Console.WriteLine("内嵌数据 "+all.Count+" 种，纺鳍地点 "+((Array)r.GetType().GetField("Places",B).GetValue(r)).Length+" 处，只能用熔岩饵 "+n+" 种"); } }
'@ -IgnoreWarnings
[Ctx]::Run('E:\Documents\Projects\silksong-fishing\bin\SilksongFishing.dll')
