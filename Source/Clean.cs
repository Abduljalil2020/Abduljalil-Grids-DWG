using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Globalization;
using System.Collections.Generic;
namespace DirectCad {
public static class Clean {
 static string T(string e,string a)=>AJLanguage.T(e,a);
 static string N(double v)=>v.ToString("0.############",CultureInfo.InvariantCulture);
 static string Literal(string s)=>"\""+string.Concat(s.Select(c=>c>126?"\\U+"+((int)c).ToString("X4"):c=='\\'||c=='"'?"\\"+c.ToString():char.IsControl(c)?" ":c.ToString()))+"\"";
 public static void Write(string[][] rows,Pt center,double scale,int unit,Choices cfg){
 string install=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Autodesk");
 string exe=Directory.GetDirectories(install,"AutoCAD 20*").OrderByDescending(x=>x).Select(x=>Path.Combine(x,"accoreconsole.exe")).First(File.Exists);
 var template=Directory.GetFiles(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Autodesk",new DirectoryInfo(Path.GetDirectoryName(exe)).Name),"acadiso.dwt",SearchOption.AllDirectories).FirstOrDefault();
 if(template==null)throw new Exception(T("Missing acadiso.dwt","قالب أوتوكاد المتري غير موجود"));
 var dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"AJ-export-"+Guid.NewGuid().ToString("N"))).FullName;
 try{
 var dst=Path.Combine(dir,"grids.dwg");File.Copy(template,dst);File.SetAttributes(dst,FileAttributes.Normal);
 var script=new StringBuilder();
 void L(string s)=>script.AppendLine(s);
 int code=new[]{6,4,5,1,2}[unit];
 L("(setvar \"FILEDIA\" 0)");L("(setvar \"TILEMODE\" 1)");L("(setvar \"OSMODE\" 0)");L("(setvar \"INSUNITS\" "+code+")");
 L("(command \"_.UCS\" \"_World\")");
 foreach(string name in new[]{"Axes","GRID-BUBBLE","GRID-TEXT","GRID-DIM"})L("(command \"_.-LAYER\" \"_New\" \""+name+"\" \"\")");
 L("(command \"_.-LAYER\" \"_Color\" \"1\" \"Axes\" \"\")");
 Pt V(string[] r,int i)=>new Pt(center.X+Pt.Num(r[i])/scale,center.Y+Pt.Num(r[i+1])/scale);
 string P(Pt p)=>N(p.X)+" "+N(p.Y);

 var axes=rows.GroupBy(r=>r[0]).Select(g=>new Axis{Name=g.Key,P=g.Select(r=>V(r,1)).Concat(new[]{V(g.Last(),3)}).ToList(),Bulges=g.Select(r=>Pt.Num(r[5])).ToList()}).ToList();
 // Size annotations in drawing units and cap them at the closest head spacing.
 var tips=axes.SelectMany(a=>new[]{a.P.First(),a.P.Last()}).ToList();
 double rad=.75/scale;
 for(int i=0;i<tips.Count;i++)for(int j=0;j<i;j++){
 double gap=tips[i].D(tips[j]);if(gap>1e-6/scale)rad=Math.Min(rad,gap*.42);
 }
 L("(setvar \"GRIDMODE\" 0)");
 // Use a centre-line pattern only for grids. Keep bubble and dimension strokes continuous.
 L("(if (and (not (tblsearch \"LTYPE\" \"CENTER\")) (findfile \"acadiso.lin\")) (command \"_.-LINETYPE\" \"_Load\" \"CENTER\" \"acadiso.lin\" \"\"))");
 L("(if (tblsearch \"LTYPE\" \"CENTER\") (command \"_.-LAYER\" \"_Ltype\" \"CENTER\" \"Axes\" \"\"))");
 L("(setvar \"LTSCALE\" "+N(rad/18)+")");
 L("(setvar \"LUPREC\" 3)");
 foreach(var a in axes){
 var line="(entmake '((0 . \"LWPOLYLINE\")(100 . \"AcDbEntity\")(8 . \"Axes\")(100 . \"AcDbPolyline\")(90 . "+a.P.Count+")(70 . 0)";
 for(int j=0;j<a.P.Count;j++)line+="(10 "+P(a.P[j])+")(42 . "+N(j<a.Bulges.Count?a.Bulges[j]:0)+")";
 L(line+"))");
  if(cfg.Labels)foreach(bool first in new[]{true,false}){
 var tip=first?a.P.First():a.P.Last();
 var adjacent=first?a.P[1]:a.P[a.P.Count-2];
 double angle=Math.Atan2(tip.Y-adjacent.Y,tip.X-adjacent.X)+(first?-2:2)*Math.Atan(first?a.Bulges.First():a.Bulges.Last());
 var p=new Pt(tip.X+rad*Math.Cos(angle),tip.Y+rad*Math.Sin(angle));
 L("(entmake '((0 . \"CIRCLE\")(8 . \"GRID-BUBBLE\")(10 "+P(p)+" 0.0)(40 . "+N(rad)+")))");
 L("(entmake '((0 . \"TEXT\")(8 . \"GRID-TEXT\")(10 "+P(p)+" 0.0)(11 "+P(p)+" 0.0)(40 . "+N(rad*Math.Min(.74,1.65/Math.Max(1,a.Name.Length)))+")(1 . "+Literal(a.Name)+")(72 . 1)(73 . 2)))");
 }}
 int expectedDims=0;
 if(cfg.CadDims){
 L("(setvar \"CLAYER\" \"GRID-DIM\")");L("(setvar \"DIMSCALE\" "+N(rad/4.5)+")");L("(setvar \"DIMDEC\" 3)");L("(setvar \"DIMZIN\" 8)");L("(setvar \"DIMTXT\" 2.8)");L("(setvar \"DIMEXO\" "+(cfg.Labels?"10":"1")+")");
 foreach(bool vert in new[]{true,false}){
 var points=axes.Where(a=>a.P.Count==2&&a.Bulges[0]==0&&Math.Abs(vert?a.P[0].X-a.P[1].X:a.P[0].Y-a.P[1].Y)<1e-6/scale).Select(a=>a.P.OrderByDescending(p=>vert?p.Y:p.X).First()).OrderBy(p=>vert?p.X:p.Y).ToList();
 if(points.Count<2)continue;double edge=points.Max(p=>vert?p.Y:p.X);
 void Dim(Pt p,Pt q,int offset){expectedDims++;var place=vert?new Pt(p.X,edge+rad*offset):new Pt(edge+rad*offset,p.Y);
 L("(command \"_.DIMLINEAR\" '("+P(p)+") '("+P(q)+") \""+(vert?"_Horizontal":"_Vertical")+"\" '("+P(place)+"))");}
 for(int j=1;j<points.Count;j++)Dim(points[j-1],points[j],4);if(points.Count>2)Dim(points.First(),points.Last(),7);
 }}
 L("(setvar \"CLAYER\" \"0\")");L("(command \"_.ZOOM\" \"_Extents\")");L("(command \"_.QSAVE\")");
 var scr=Path.Combine(dir,"export.scr");File.WriteAllText(scr,script.ToString(),Encoding.ASCII);
 using var proc=Process.Start(new ProcessStartInfo(exe,"/i \""+dst+"\" /s \""+scr+"\""){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=dir});
 if(!proc.WaitForExit(90000)){proc.Kill();throw new TimeoutException();}
 var result=Reader.Read(dst);var records=result.Select(x=>x.Split('|')).Where(r=>r.Length==11).ToList();
 var lines=records.Where(r=>r[0]=="LINE"&&r[1]=="Axes").ToList();
 if(records.Count(r=>r[0]=="DIMENSION")!=expectedDims||result[0]!=code.ToString()||lines.Count!=rows.Length||records.Any(r=>r[1]!="Axes"&&!r[1].StartsWith("GRID-"))||records.Count(r=>r[0]=="CIRCLE")!=(cfg.Labels?axes.Count*2:0))throw new Exception(T("Export verification failed","فشل التحقق من ملف الكاد")+" "+result[0]+" / "+lines.Count+" / "+rows.Length+" dims "+records.Count(r=>r[0]=="DIMENSION")+"/"+expectedDims+" other "+string.Join(",",records.Select(r=>r[1]).Distinct()));
 foreach(var r in rows){
 int i=lines.FindIndex(l=>Pt.Parse(l[5]).D(V(r,1))*scale<.00001&&Pt.Parse(l[6]).D(V(r,3))*scale<.00001&&Math.Abs((l[4]==""?0:Pt.Num(l[4]))-Pt.Num(r[5]))<1e-7);
 if(i<0)throw new Exception(T("Geometry mismatch","اختلاف هندسي")+" "+r[0]);lines.RemoveAt(i);}
 if(cfg.Labels)foreach(var a in axes)if(records.Count(r=>r[0]=="TEXT"&&r[2]==a.Name)!=2)throw new Exception(T("Label mismatch","اختلاف التسمية")+" "+a.Name);
 File.Copy(dst,cfg.Output,false);
 }finally{try{Directory.Delete(dir,true);}catch(IOException){}}
 }
}
}
