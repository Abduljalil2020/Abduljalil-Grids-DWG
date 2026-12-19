using System;
using System.Collections.Generic;
using System.Linq;
using Autodesk.Revit.DB;
namespace DirectCad {
internal static class Elevations {
 internal static void Align(Document doc,HashSet<string> names,List<string> report,int heads){
 var members=new HashSet<ElementId>(new FilteredElementCollector(doc).OfClass(typeof(MultiSegmentGrid)).Cast<MultiSegmentGrid>().Where(m=>names.Contains(m.Name)).SelectMany(m=>m.GetGridIds()));
 var views=new FilteredElementCollector(doc).OfClass(typeof(ViewSection)).Cast<ViewSection>()
 .Where(v=>!v.IsTemplate&&v.ViewType==ViewType.Elevation&&v.GetPrimaryViewId()==ElementId.InvalidElementId&&
 Math.Max(Math.Abs(v.ViewDirection.X),Math.Abs(v.ViewDirection.Y))>.999999).ToList();
 foreach(var v in views){
 var lines=new List<(Grid g,Line curve)>();
 int skipped=0;
 foreach(var g in new FilteredElementCollector(doc,v.Id).OfClass(typeof(Grid)).Cast<Grid>().Where(g=>members.Contains(g.Id)||names.Contains(g.Name))){
 try{
 var curves=g.GetCurvesInView(DatumExtentType.ViewSpecific,v);
 if(curves.Count==1&&curves[0] is Line ln&&Math.Abs(ln.Direction.Z)>.99999999)lines.Add((g,ln));
 else skipped++;
 }catch(Autodesk.Revit.Exceptions.ArgumentException){skipped++;}
 }
 if(lines.Count==0)continue;
 var low=lines.Min(t=>Math.Min(t.curve.GetEndPoint(0).Z,t.curve.GetEndPoint(1).Z));
 var high=lines.Max(t=>Math.Max(t.curve.GetEndPoint(0).Z,t.curve.GetEndPoint(1).Z));
 int done=0;
 foreach(var item in lines){
 var grid=item.g;var line=item.curve;
 using var sub=new SubTransaction(doc);sub.Start();
 try{
 var p=line.GetEndPoint(0);var q=line.GetEndPoint(1);
 var target=Line.CreateBound(new XYZ(p.X,p.Y,p.Z<q.Z?low:high),new XYZ(q.X,q.Y,p.Z<q.Z?high:low));
 foreach(var end in new[]{DatumEnds.End0,DatumEnds.End1})grid.SetDatumExtentType(end,v,DatumExtentType.ViewSpecific);
 grid.SetCurveInView(DatumExtentType.ViewSpecific,v,target);
 if(sub.Commit()==TransactionStatus.Committed)done++;else skipped++;
 }catch(Exception e) when(e is Autodesk.Revit.Exceptions.ArgumentException||e is Autodesk.Revit.Exceptions.InvalidOperationException||e is ArgumentException||e is InvalidOperationException){
 if(sub.GetStatus()==TransactionStatus.Started)sub.RollBack();skipped++;
 }
 }
 doc.Regenerate();
 if(heads!=0){
 // The same bent datum can project more than once. Retain every line and label the nearest segment.
 var axis=v.RightDirection; if(axis.X+axis.Y<0)axis=-axis;
 var groups=lines.GroupBy(l=>l.g.Name,StringComparer.OrdinalIgnoreCase)
 .Select(group=>group.OrderBy(t=>Math.Abs((t.g.Curve.Evaluate(.5,true)-v.Origin).DotProduct(v.ViewDirection))).ToArray())
 .OrderBy(group=>group[0].curve.GetEndPoint(0).DotProduct(axis)).ToList();
  // Fit one row of 13 mm heads with a 2 mm paper clearance.
 var xs=groups.Select(a=>a[0].curve.GetEndPoint(0).DotProduct(axis)).ToArray();
 double spacing=xs.Skip(1).Select((x,i)=>x-xs[i]).DefaultIfEmpty(double.PositiveInfinity).Min();
 if(heads!=4&&spacing*304.8<15*v.Scale){
 int scale=(int)Math.Floor(spacing*304.8/15);
 if(scale>=5)scale-=scale%5;
 if(scale>=1){
 try{
 v.Scale=scale;doc.Regenerate();
 report.Add(v.Name+" 1:"+v.Scale);
 }catch(Autodesk.Revit.Exceptions.InvalidOperationException){ /* Controlled by template. Report below. */ }
 }
 if(spacing*304.8<15*v.Scale)report.Add(v.Name+AJLanguage.T(" • check head clearance"," • راجع المسافة بين الدوائر"));
 }
 // Extend level lines in this elevation only. Preserve existing wider extents.
 double margin=36*v.Scale/304.8;
 double left=lines.Min(t=>t.curve.GetEndPoint(0).DotProduct(axis))-margin;
 double right=lines.Max(t=>t.curve.GetEndPoint(0).DotProduct(axis))+margin;
 foreach(var level in new FilteredElementCollector(doc,v.Id).OfClass(typeof(Level)).Cast<Level>().ToList()){
 using var edit=new SubTransaction(doc);edit.Start();
 try{
 var ln=level.GetCurvesInView(DatumExtentType.ViewSpecific,v).OfType<Line>().Single();
 var a=ln.GetEndPoint(0);var b=ln.GetEndPoint(1);
 double x0=a.DotProduct(axis),x1=b.DotProduct(axis);
 if(Math.Abs(ln.Direction.DotProduct(axis))<.999999)throw new InvalidOperationException();
 var start=a+axis*(x0<x1?Math.Min(0,left-x0):Math.Max(0,right-x0));
 var finish=b+axis*(x0<x1?Math.Max(0,right-x1):Math.Min(0,left-x1));
 if(!a.IsAlmostEqualTo(start)||!b.IsAlmostEqualTo(finish)){
 foreach(var end in new[]{DatumEnds.End0,DatumEnds.End1})level.SetDatumExtentType(end,v,DatumExtentType.ViewSpecific);
 level.SetCurveInView(DatumExtentType.ViewSpecific,v,Line.CreateBound(start,finish));
 }
 edit.Commit();
 }catch(Exception ex) when(ex is Autodesk.Revit.Exceptions.ArgumentException||ex is Autodesk.Revit.Exceptions.InvalidOperationException||ex is InvalidOperationException||ex is ArgumentException){
 if(edit.GetStatus()==TransactionStatus.Started)edit.RollBack();
 report.Add(v.Name+" / "+level.Name+AJLanguage.T(" • check level clearance"," • راجع امتداد المنسوب"));
 }
 }
 foreach(var group in groups){


 using var labels=new SubTransaction(doc);labels.Start();
 try{
 for(int j=0;j<group.Length;j++){
 var g=group[j].g;
 var c=group[j].curve;
 var top=c.GetEndPoint(0).Z>c.GetEndPoint(1).Z?DatumEnds.End0:DatumEnds.End1;
 foreach(var end in new[]{DatumEnds.End0,DatumEnds.End1}){
 bool show=j==0&&(heads==1||(heads==2&&end==top)||(heads==3&&end!=top));
 if(!g.HasBubbleInView(end,v)){
 if(show)throw new InvalidOperationException();
 continue;
 }
 bool visible=g.IsBubbleVisibleInView(end,v);
 if(show&&!visible)g.ShowBubbleInView(end,v);
 if(!show&&visible)g.HideBubbleInView(end,v);
 }
 }
 labels.Commit();
 }catch(Exception e) when(e is Autodesk.Revit.Exceptions.ArgumentException||e is Autodesk.Revit.Exceptions.InvalidOperationException||e is ArgumentException||e is InvalidOperationException){
 if(labels.GetStatus()==TransactionStatus.Started)labels.RollBack();
 report.Add(v.Name+" / "+group[0].g.Name+AJLanguage.T(" • check label"," • راجع التسمية"));
 }
 }
 doc.Regenerate();
 }
 report.Add(v.Name+" • "+done+AJLanguage.T(" aligned"," تمت محاذاتها")+(skipped>0?" / "+skipped+AJLanguage.T(" skipped"," لم تتغير"):""));
 }
 }
}
}
