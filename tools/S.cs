using System; using System.IO; using System.Text; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
public static class Scan {
 static long L(object o,string k)=>Convert.ToInt64(((Dictionary<string,object>)o)[k]);
 static Dictionary<string,object> M(object o)=>(Dictionary<string,object>)o;
 static bool Contains(byte[] b,byte[] n)=>b.AsSpan().IndexOf(n)>=0;
 public static void Run(string aa,string outp){ var files=Directory.GetFiles(aa,"*.bundle",SearchOption.AllDirectories); var sb=new StringBuilder(); var lk=new object(); var need=new[]{"GetReelbugFromWaterSurface","GetReelbugData","LinecasterToolState"}.Select(Encoding.UTF8.GetBytes).ToArray(); var names=new[]{"GetReelbugFromWaterSurface","GetReelbugData","LinecasterToolState"};
  Parallel.ForEach(files,new ParallelOptions{MaxDegreeOfParallelism=6},f=>{ var rel=Path.GetRelativePath(aa,f).Replace('\\','/'); var o=new StringBuilder(); try{
   foreach(var n in B.Load(f,true))o.Append("CAB\t"+n.Key+"\t"+rel+"\n");
   var nm=Path.GetFileName(f); if(!(nm.StartsWith("textures")||nm.StartsWith("sfx")||nm.StartsWith("audio")||nm.StartsWith("materials")||nm.StartsWith("atlases")||nm.StartsWith("animations"))) foreach(var n in B.Load(f)){ if(n.Key.EndsWith(".resS")||n.Key.EndsWith(".resource"))continue; 
     SF sf=null; for(int i=0;i<need.Length;i++) if(Contains(n.Value,need[i])){ sf??=new SF(n.Key,n.Value); foreach(var ob in sf.objs) if(sf.d.AsSpan((int)ob.off,ob.size).IndexOf(need[i])>=0) o.Append("HIT\t"+names[i]+"\t"+rel+"\t"+n.Key+"\t"+ob.id+"\t"+ob.t.cls+"\t"+ob.size+"\n"); }
     sf??=new SF(n.Key,n.Value); if(!sf.tt)continue;
     bool isScene=rel.StartsWith("scenes"); foreach(var ob in sf.objs.Where(x=>x.t.cls==114)){ bool rs=sf.Has(ob,"reelbugGroupPersistentChance"); bool sm=isScene&&sf.Has(ob,"mapZone")&&sf.Has(ob,"sceneType"); if(!rs&&!sm)continue; var v=M(sf.Read(ob)); if(sm){o.Append("ZONE\t"+rel+"\t"+v["mapZone"]+"\n");continue;}
      long gid=L(v["m_GameObject"],"m_PathID"); var path=""; double x=0,y=0; string act=""; if(sf.by.TryGetValue(gid,out var go)){ var gv=M(sf.Read(go)); var comps=(List<object>)gv["m_Component"]; long tid=L(M(comps[0])["component"],"m_PathID"); bool first=true; while(tid!=0&&sf.by.TryGetValue(tid,out var to)){ var t=M(sf.Read(to)); var pos=M(t["m_LocalPosition"]); var sc=M(t["m_LocalScale"]); if(first){x=Convert.ToDouble(pos["x"]);y=Convert.ToDouble(pos["y"]);first=false;} else {x=x*Convert.ToDouble(sc["x"])+Convert.ToDouble(pos["x"]); y=y*Convert.ToDouble(sc["y"])+Convert.ToDouble(pos["y"]);} var g2=M(sf.Read(sf.by[L(t["m_GameObject"],"m_PathID")])); path=g2["m_Name"]+(path==""?"":"/"+path); act=(Convert.ToBoolean(g2["m_IsActive"])?"1":"0")+act; tid=L(t["m_Father"],"m_PathID"); } }
      Func<string,string> pp=k=>{var q=v[k]; int fi=(int)L(q,"m_FileID"); return (fi==0?"":sf.ext[fi-1].Split('/').Last())+":"+L(q,"m_PathID");};
      o.Append("SRC\t"+rel+"\t"+path+"\t"+act+"\t"+x.ToString("F1")+"\t"+y.ToString("F1")+"\t"+v["rejectReelbugLure"]+"\t"+pp("reelbugGroup")+"\t"+pp("reelbugGroupPersistent")+"\t"+v["reelbugGroupPersistentChance"]+"\n"); } }
   }catch(Exception e){o.Append("ERR\t"+rel+"\t"+e.GetType().Name+" "+e.Message+"\n");} lock(lk)sb.Append(o); });
  File.WriteAllText(outp,sb.ToString()); }
}
