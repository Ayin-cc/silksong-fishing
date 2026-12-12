using System; using System.IO; using System.Text; using System.Collections.Generic; using System.Linq; using System.Threading.Tasks;
public class R { public byte[] b; public int p; public bool be; public R(byte[] x,bool e=false){b=x;be=e;}
 public byte U8()=>b[p++]; ulong N(int n){ulong v=0; if(be)for(int i=0;i<n;i++)v=v<<8|b[p+i]; else for(int i=n-1;i>=0;i--)v=v<<8|b[p+i]; p+=n; return v;}
 public ushort U16()=>(ushort)N(2); public uint U32()=>(uint)N(4); public int I32()=>(int)N(4); public long I64()=>(long)N(8); public ulong U64()=>N(8);
 public float F()=>BitConverter.Int32BitsToSingle(I32()); public double D()=>BitConverter.Int64BitsToDouble(I64());
 public string Z(){int s=p; while(b[p]!=0)p++; return Encoding.UTF8.GetString(b,s,p++-s);} public void A(int n=4){p=(p+n-1)/n*n;} }
public class TN { public string type,name; public int size,meta,level; public bool arr; public List<TN> c=new List<TN>(); }
public class TI { public int cls; public short script; public TN tree; }
public class Obj { public long id; public long off; public int size; public TI t; public SF f; }
public class SF { public string name; public byte[] d; public List<TI> types=new List<TI>(); public List<Obj> objs=new List<Obj>(); public Dictionary<long,Obj> by=new Dictionary<long,Obj>(); public List<string> ext=new List<string>(); public bool tt; public bool be;
 const string CS="AABB|AnimationClip|AnimationCurve|AnimationState|Array|Base|BitField|bitset|bool|char|ColorRGBA|Component|data|deque|double|dynamic_array|FastPropertyName|first|float|Font|GameObject|Generic Mono|GradientNEW|GUID|GUIStyle|int|list|long long|map|Matrix4x4f|MdFour|MonoBehaviour|MonoScript|m_ByteSize|m_Curve|m_EditorClassIdentifier|m_EditorHideFlags|m_Enabled|m_ExtensionPtr|m_GameObject|m_Index|m_IsArray|m_IsStatic|m_MetaFlag|m_Name|m_ObjectHideFlags|m_PrefabInternal|m_PrefabParentObject|m_Script|m_StaticEditorFlags|m_Type|m_Version|Object|pair|PPtr<Component>|PPtr<GameObject>|PPtr<Material>|PPtr<MonoBehaviour>|PPtr<MonoScript>|PPtr<Object>|PPtr<Prefab>|PPtr<Sprite>|PPtr<TextAsset>|PPtr<Texture>|PPtr<Texture2D>|PPtr<Transform>|Prefab|Quaternionf|Rectf|RectInt|RectOffset|second|set|short|size|SInt16|SInt32|SInt64|SInt8|staticvector|string|TextAsset|TextMesh|Texture|Texture2D|Transform|TypelessData|UInt16|UInt32|UInt64|UInt8|unsigned int|unsigned long long|unsigned short|vector|Vector2f|Vector3f|Vector4f|m_ScriptingClassIdentifier|Gradient|Type*|int2_storage|int3_storage|BoundsInt|m_CorrespondingSourceObject|m_PrefabInstance|m_PrefabAsset|FileSize|Hash128|RenderingLayerMask|fixed_bitset|EntityId";
 static byte[] cs=Encoding.UTF8.GetBytes(CS.Replace('|','\0')+"\0");
 static string S(byte[] b,int o){int e=o; while(e<b.Length&&b[e]!=0)e++; return Encoding.UTF8.GetString(b,o,e-o);}
 static string Str(byte[] loc,uint o)=> (o&0x80000000)!=0?S(cs,(int)(o&0x7fffffff)):S(loc,(int)o);
 public SF(string n,byte[] data){name=n;d=data; var h=new R(d,true); h.p=8; int ver=h.I32(); h.p=16; be=h.U8()!=0; h.p=20; uint ms=h.U32(); h.I64(); long doff=h.I64(); h.I64();
  var r=new R(d,be){p=h.p}; r.Z(); r.I32(); tt=r.U8()!=0; int nt=r.I32(); for(int i=0;i<nt;i++)types.Add(T(r,false,ver));
  int no=r.I32(); for(int i=0;i<no;i++){r.A(); var o=new Obj{id=r.I64(),off=r.I64()+doff,size=(int)r.U32(),f=this}; o.t=types[r.I32()]; objs.Add(o); by[o.id]=o;}
  int ns=r.I32(); for(int i=0;i<ns;i++){r.I32(); r.A(); r.I64();}
  int ne=r.I32(); for(int i=0;i<ne;i++){r.Z(); r.p+=16; r.I32(); ext.Add(r.Z());} }
 TI T(R r,bool rf,int ver){var t=new TI{cls=r.I32()}; r.U8(); t.script=(short)r.U16(); if(t.cls==114||(rf&&t.script>=0))r.p+=16; r.p+=16;
  if(tt){int n=r.I32(),sl=r.I32(); int bs=r.p; r.p+=n*32; var loc=new byte[sl]; Array.Copy(d,r.p,loc,0,sl); int after=r.p+sl; r.p=bs; var st=new List<TN>();
   for(int i=0;i<n;i++){r.U16(); var x=new TN{level=r.U8()}; x.arr=(r.U8()&1)!=0; x.type=Str(loc,r.U32()); x.name=Str(loc,r.U32()); x.size=r.I32(); r.I32(); x.meta=r.I32(); r.I64(); while(st.Count>x.level)st.RemoveAt(st.Count-1); if(st.Count>0)st[st.Count-1].c.Add(x); else t.tree=x; st.Add(x);}
   r.p=after; int nd=r.I32(); r.p+=4*nd;} return t;}
 public object Read(Obj o){var r=new R(d,be){p=(int)o.off}; return V(r,o.t.tree); }

 object V(R r,TN n){object v; switch(n.type){
  case "bool":v=r.U8()!=0;break; case "SInt8":v=(sbyte)r.U8();break; case "UInt8":case "char":v=r.U8();break; case "short":case "SInt16":v=(short)r.U16();break; case "unsigned short":case "UInt16":v=r.U16();break;
  case "int":case "SInt32":v=r.I32();break; case "unsigned int":case "UInt32":case "Type*":v=r.U32();break; case "long long":case "SInt64":v=r.I64();break; case "unsigned long long":case "UInt64":case "FileSize":v=r.U64();break;
  case "float":v=r.F();break; case "double":v=r.D();break;
  case "string":{int l=r.I32(); v=Encoding.UTF8.GetString(r.b,r.p,l); r.p+=l; r.A(); return v;}
  case "TypelessData":{int l=r.I32(); var x=new byte[l]; Array.Copy(r.b,r.p,x,0,l); r.p+=l; r.A(); return x;}
  case "ManagedReferencesRegistry": return "<managedrefs>";
  default: if(n.c.Count==1&&n.c[0].type=="Array"){v=Arr(r,n.c[0]); if((n.c[0].meta&0x4000)!=0)r.A();} else if(n.arr&&n.c.Count==2){v=Arr(r,n);} else {var m=new Dictionary<string,object>(); foreach(var c in n.c)m[c.name]=V(r,c); v=m;} break;}
  if((n.meta&0x4000)!=0)r.A(); return v;}
 object Arr(R r,TN a){int l=r.I32(); var e=a.c[1]; if(l<0||l>r.b.Length)throw new Exception("bad len"); if(e.type=="UInt8"||e.type=="char"||e.type=="SInt8"){var x=new byte[l]; Array.Copy(r.b,r.p,x,0,l); r.p+=l; return x;} var L=new List<object>(l); for(int i=0;i<l;i++)L.Add(V(r,e)); return L;}
 public bool Has(Obj o,string field)=>o.t.tree!=null&&o.t.tree.c.Any(x=>x.name==field);
}
public static class B {
 static byte[] Lz4(byte[] s,int so,int sl,int dl){var d=new byte[dl]; int i=so,e=so+sl,o=0; while(i<e){int t=s[i++]; int l=t>>4; if(l==15){int x; do{x=s[i++]; l+=x;}while(x==255);} Buffer.BlockCopy(s,i,d,o,l); i+=l;o+=l; if(i>=e)break; int off=s[i]|s[i+1]<<8; i+=2; l=t&15; if(l==15){int x; do{x=s[i++]; l+=x;}while(x==255);} l+=4; for(int k=0;k<l;k++){d[o]=d[o-off];o++;}} return d;}
 public static List<KeyValuePair<string,byte[]>> Load(string path,bool dirOnly=false){ using(var fs=File.OpenRead(path)){ var hb=new byte[Math.Min(fs.Length,256)]; fs.Read(hb,0,hb.Length); var r=new R(hb,true); r.Z(); int v=r.I32(); r.Z(); r.Z(); r.I64(); int cs=r.I32(),us=r.I32(),fl=r.I32(); if(v>=7)r.A(16);
  long pos=(fl&0x80)!=0?fs.Length-cs:r.p; var ib=new byte[cs]; fs.Position=pos; fs.ReadExactly(ib,0,cs); int cm=fl&63; var inf=cm==0?ib:(cm==1?throw new Exception("lzma"):Lz4(ib,0,cs,us));
  var q=new R(inf,true){p=16}; int nb=q.I32(); var bl=new List<int[]>(); for(int i=0;i<nb;i++)bl.Add(new[]{(int)q.U32(),(int)q.U32(),(int)q.U16()}); int nn=q.I32(); var ns=new List<(long,long,string)>(); for(int i=0;i<nn;i++){var a=q.I64();var z=q.I64();q.I32();ns.Add((a,z,q.Z()));}
  var res=new List<KeyValuePair<string,byte[]>>(); if(dirOnly){foreach(var n in ns)res.Add(new(n.Item3,null)); return res;}
  long ds=(fl&0x80)!=0?r.p:pos+cs; if((fl&0x200)!=0)ds=(ds+15)/16*16; fs.Position=ds; long tot=bl.Sum(x=>(long)x[0]); var all=new byte[tot]; long o=0; foreach(var x in bl){var c=new byte[x[1]]; fs.ReadExactly(c,0,x[1]); int m=x[2]&63; if(m==1)throw new Exception("lzma"); var u=m==0?c:Lz4(c,0,c.Length,x[0]); Buffer.BlockCopy(u,0,all,(int)o,u.Length); o+=u.Length;}
  foreach(var n in ns){var x=new byte[n.Item2]; Buffer.BlockCopy(all,(int)n.Item1,x,0,(int)n.Item2); res.Add(new(n.Item3,x));} return res; }}
 public static List<SF> Files(string path)=>Load(path).Where(x=>!x.Key.EndsWith(".resS")&&!x.Key.EndsWith(".resource")).Select(x=>new SF(x.Key,x.Value)).ToList();
 public static void J(StringBuilder s,object v){ switch(v){case null:s.Append("null");break; case string x:s.Append(System.Text.Json.JsonSerializer.Serialize(x));break; case bool x:s.Append(x?"true":"false");break; case byte[] x:s.Append("\"b64:").Append(Convert.ToBase64String(x)).Append('"');break; case Dictionary<string,object> m:{s.Append('{');bool f=true;foreach(var k in m){if(!f)s.Append(',');f=false;J(s,k.Key);s.Append(':');J(s,k.Value);}s.Append('}');break;} case List<object> l:{s.Append('[');for(int i=0;i<l.Count;i++){if(i>0)s.Append(',');J(s,l[i]);}s.Append(']');break;} case float x:s.Append(float.IsFinite(x)?x.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"null");break; case double x:s.Append(double.IsFinite(x)?x.ToString("R",System.Globalization.CultureInfo.InvariantCulture):"null");break; default:s.Append(Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture));break;}}
 public static void Dump(string path,string outp){var s=new StringBuilder("["); bool f=true; foreach(var sf in Files(path)){ if(!f)s.Append(",\n"); f=false; s.Append("{\"file\":"); J(s,sf.name); s.Append(",\"ext\":"); J(s,sf.ext.Cast<object>().ToList()); s.Append(",\"objs\":["); bool g=true; foreach(var o in sf.objs){ if(!g)s.Append(",\n"); g=false; s.Append("{\"id\":\""+o.id+"\",\"cls\":"+o.t.cls+",\"v\":"); try{J(s,sf.tt?sf.Read(o):null);}catch(Exception e){J(s,"ERR "+e.Message);} s.Append('}');} s.Append("]}");} s.Append(']'); File.WriteAllText(outp,s.ToString());}
}
