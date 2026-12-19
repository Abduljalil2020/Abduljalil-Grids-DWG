using System;
using System.Linq;
using System.Collections.Generic;
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
namespace DirectCad {
public class Ribbon:IExternalApplication {
 public Result OnStartup(UIControlledApplication ui){
 var p=ui.CreateRibbonPanel(GridVersion.Title);
 var b=(PushButton)p.AddItem(new PushButtonData("AJGridDWG","AJ GRIDS\nv"+GridVersion.Display,typeof(Grids).Assembly.Location,typeof(Grids).FullName));
 using(var stream=GridLogo.Open()){
 var frames=System.Windows.Media.Imaging.BitmapDecoder.Create(stream,System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad).Frames;
 b.LargeImage=frames.First(f=>f.PixelWidth==32);b.Image=frames.First(f=>f.PixelWidth==16);
 }
 var remove=(PushButton)p.AddItem(new PushButtonData("AJGridsRemove",AJLanguage.T("Uninstall\nAJ GRIDS","إزالة تثبيت\nأداة المحاور"),typeof(Grids).Assembly.Location,typeof(RemoveGrids).FullName));
 remove.ToolTip=AJLanguage.T("Remove this version after closing Revit","إزالة هذه النسخة بعد إغلاق ريفيت");
 b.ToolTip=AJLanguage.T("Review DWG grids, compare and document","مراجعة محاور الكاد ومقارنتها وإخراجها");return Result.Succeeded;}
 public Result OnShutdown(UIControlledApplication ui)=>Result.Succeeded;
}
[Autodesk.Revit.Attributes.Transaction(Autodesk.Revit.Attributes.TransactionMode.Manual)]
public class RemoveGrids:IExternalCommand {
 public Result Execute(ExternalCommandData data,ref string message,ElementSet elements){
 string year=data.Application.Application.VersionNumber;
 string file=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AbduljalilGridsDWG","Setup",GridVersion.Display,"Setup.exe");
 if(!System.IO.File.Exists(file)){TaskDialog.Show(GridVersion.Title,AJLanguage.T("Run the installer to uninstall.","شغّل ملف التثبيت لإزالة الأداة."));return Result.Cancelled;}
 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file,"--remove-year "+year){UseShellExecute=false});
 return Result.Succeeded;
 }
}
public static class Model {
 static string T(string en,string ar)=>AJLanguage.T(en,ar);
 static IEnumerable<E> All<E>(Document d)where E:Element=>new FilteredElementCollector(d).OfClass(typeof(E)).Cast<E>();
 static XYZ XY(XYZ p)=>new XYZ(p.X,p.Y,0);
 static XYZ Point(string[] r,int i)=>new XYZ(Pt.Num(r[i])/.3048,Pt.Num(r[i+1])/.3048,0);
 static bool Same(Curve c,string[] r,double tol){
 var a=Point(r,1);var b=Point(r,3);var u=XY(c.GetEndPoint(0));var v=XY(c.GetEndPoint(1));
 if(Math.Min(a.DistanceTo(u)+b.DistanceTo(v),a.DistanceTo(v)+b.DistanceTo(u))>tol*2)return false;
 var delta=b-a;var mid=(a+b)*.5+new XYZ(delta.Y,-delta.X,0)*(.5*Pt.Num(r[5]));
 return XY(c.Evaluate(.5,true)).DistanceTo(mid)<=tol;
 }
 public static string Run(Document d,string[][] rows,Choices cfg,bool interactive){
 var grids=All<Grid>(d).ToList();var multis=All<MultiSegmentGrid>(d).ToList();
 var pieces=new HashSet<ElementId>(multis.SelectMany(m=>m.GetGridIds()));
 var simple=grids.Where(g=>!pieces.Contains(g.Id)).ToList();
 var todo=new List<Action>();var add=new List<string[]>();var report=new List<string>();var used=new HashSet<ElementId>();
 var selected=new List<Grid>();double tol=Math.Max(1e-6,cfg.Tolerance/304.8);
 var names=new HashSet<string>(rows.Select(r=>r[0]),StringComparer.OrdinalIgnoreCase);
 var blocked=false;
 var repairPlan=d.ActiveView as ViewPlan;
 var scaled=new List<(Grid grid,string[] row)>();
 foreach(var group in rows.GroupBy(r=>r[0])){
 var name=group.Key;var r=group.First();bool Eq(string n)=>string.Equals(n,name,StringComparison.OrdinalIgnoreCase);
 var multi=multis.FirstOrDefault(m=>Eq(m.Name));var grid=simple.FirstOrDefault(g=>Eq(g.Name));
 if(multi!=null){
 var curves=multi.GetGridIds().Select(id=>((Grid)d.GetElement(id)).Curve).ToList();
 bool same=group.All(row=>{int i=curves.FindIndex(c=>Same(c,row,tol));if(i<0)return false;curves.RemoveAt(i);return true;})&&curves.Count==0;
 report.Add(name+(same?T(" • matched"," • مطابق"):T(" • segment conflict"," • اختلاف الأجزاء")));if(!same)blocked=true;continue;}
 if(grid==null&&group.Count()==1){
 var candidates=simple.Where(g=>Same(g.Curve,r,tol)).ToList();
 if(candidates.Count>0){
 var candidate=candidates.First();
 if(candidates.Count!=1||names.Contains(candidate.Name)||!used.Add(candidate.Id)||candidate.Pinned||!(candidate.Curve is Line)){blocked=true;report.Add(name+T(" • geometry conflict"," • تعارض هندسي"));continue;}
 report.Add(candidate.Name+" → "+name);todo.Add(()=>candidate.Name=name);selected.Add(candidate);continue;}}
 if(grid==null){report.Add("+ "+name);add.AddRange(group);continue;}
 selected.Add(grid);
 if(group.Count()==1&&Same(grid.Curve,r,tol)){report.Add(name+T(" • matched"," • مطابق"));continue;}
 if(group.Count()==1&&grid.Curve is Line ln&&Pt.Num(r[5])==0&&!grid.Pinned&&grid.GroupId==ElementId.InvalidElementId){
 var p=Point(r,1);var q=Point(r,3);var a=XY(ln.GetEndPoint(0));var b=XY(ln.GetEndPoint(1));
 if((q-p).DotProduct(b-a)<0){var tmp=p;p=q;q=tmp;}
 // Only treat a complete 1000:1 match about the internal origin as a unit repair.
 if(a.DistanceTo(p*1000)<.001 && b.DistanceTo(q*1000)<.001){
 scaled.Add((grid,r));
 report.Add(name+T(" • Revit is 1000× the DWG size"," • أبعاد ريفيت أكبر من الكاد ١٠٠٠ مرة"));
 continue;
 }
 var move=p-a;
 if((q-b).DistanceTo(move)<=tol&&move.GetLength()>1e-7){
 report.Add(name+" ΔX "+(move.X*304.8).ToString("0.##")+" ΔY "+(move.Y*304.8).ToString("0.##")+" mm");
 todo.Add(()=>ElementTransformUtils.MoveElement(d,grid.Id,move));continue;}}
  blocked=true;
 report.Add(name+(grid.Pinned?T(" • pinned"," • مثبّت"):grid.GroupId!=ElementId.InvalidElementId?T(" • grouped"," • داخل مجموعة"):
 group.Count()!=1||!(grid.Curve is Line)||Pt.Num(r[5])!=0?T(" • shape changed"," • اختلاف شكل المحور"):
 T(" • length or direction changed"," • اختلاف الطول أو الاتجاه")));
 }
 if(scaled.Count>0){
 if(!interactive&&repairPlan==null)repairPlan=All<ViewPlan>(d).FirstOrDefault(v=>!v.IsTemplate&&v.ViewType==ViewType.FloorPlan);
 if(scaled.Count!=names.Count||scaled.Count<2||repairPlan==null){
 blocked=true;report.Add(T("Open a plan and select a consistent set of at least two straight grids.","افتح مسقطًا وحدد محورين مستقيمين على الأقل لهما نفس فرق المقياس."));
 }
 if(!cfg.Update)report.Insert(0,T("Verify millimetres and placement. Enable Update matched straight grids to correct the scale on a copy.","راجع الملليمتر وموضع المحاور، وفعّل تحديث المحاور المستقيمة المطابقة لتصحيح المقياس على نسخة."));
 }
 if(cfg.Compare){
 report.AddRange(simple.Cast<Element>().Concat(multis).Where(g=>!names.Contains(g.Name)&&!used.Contains(g.Id)).Select(g=>T("Revit only • ","ريفيت فقط • ")+g.Name));
 return string.Join("\n",report);}
 if(blocked||(!cfg.Update&&(todo.Count>0||scaled.Count>0)))throw new Exception(T("Review conflicts before applying.","راجع التعارضات قبل التنفيذ.")+"\n"+string.Join("\n",report));
 if(todo.Count>0&&interactive&&TaskDialog.Show(GridVersion.Title,string.Join("\n",report)+T("\nMove or rename matching grids? Check constraints and dimensions.","\nتطبيق النقل أو إعادة التسمية؟ راجع القيود والأبعاد."),TaskDialogCommonButtons.Yes|TaskDialogCommonButtons.Cancel,TaskDialogResult.Cancel)!=TaskDialogResult.Yes)throw new OperationCanceledException();
 if(scaled.Count>0){
 if(interactive&&TaskDialog.Show(GridVersion.Title,string.Join("\n",report)+T("\nDivide positions and lengths by 1000? This may move dependent elements. Use a copy.","\nتصحيح مواضع وأطوال المحاور بالقسمة على ١٠٠٠؟ قد تتحرك العناصر المرتبطة. استخدم نسخة."),TaskDialogCommonButtons.Yes|TaskDialogCommonButtons.Cancel,TaskDialogResult.Cancel)!=TaskDialogResult.Yes)throw new OperationCanceledException();
 foreach(var pair in scaled){
 var g=pair.grid;
 // Shorten on the existing datum before translating it. Keep the view plane and orientation.
 var line=g.GetCurvesInView(DatumExtentType.Model,repairPlan).Single();
 var a=line.GetEndPoint(0);var b=line.GetEndPoint(1);
 var mid=(a+b)*.5;
 var half=(b-a).Normalize()*(Point(pair.row,1).DistanceTo(Point(pair.row,3))*.5);
 try{g.SetCurveInView(DatumExtentType.Model,repairPlan,Line.CreateBound(mid-half,mid+half));}
 catch(Autodesk.Revit.Exceptions.ArgumentException ex){throw new InvalidOperationException(g.Name+" • "+T("Could not resize the datum","تعذر تصحيح طول المحور"),ex);}
 }
 d.Regenerate();
 foreach(var pair in scaled){
 var target=(Point(pair.row,1)+Point(pair.row,3))*.5;
 ElementTransformUtils.MoveElement(d,pair.grid.Id,target-XY(pair.grid.Curve.Evaluate(.5,true)));
 }
 d.Regenerate();
 foreach(var pair in scaled)if(!Same(pair.grid.Curve,pair.row,Math.Min(tol,.0001)))throw new InvalidOperationException(pair.grid.Name+T(" • verification failed"," • فشل التحقق من التصحيح"));
 }
 foreach(var act in todo)act();
 if(add.Count>0)Grids.CreateConfigured(d,add.ToArray(),cfg.Bubbles);d.Regenerate();
 if(cfg.ElevationEnds)Elevations.Align(d,names,report,cfg.ElevationHeads);
 if(cfg.Align||cfg.Dimensions||cfg.Sheet||cfg.Bubbles>0){
 var all=All<Grid>(d).ToList();var multiIds=new HashSet<ElementId>(All<MultiSegmentGrid>(d).SelectMany(m=>m.GetGridIds()));
 var chosen=all.Where(g=>!multiIds.Contains(g.Id)&&names.Contains(g.Name)).ToArray();
 var view=d.ActiveView as ViewPlan;
 if(cfg.Sheet){
 var level=All<Level>(d).OrderBy(l=>Math.Abs(l.Elevation)).First();
 view=ViewPlan.Create(d,All<ViewFamilyType>(d).First(t=>t.ViewFamily==ViewFamily.FloorPlan).Id,level.Id);
 string planName=T("Grid layout","مسقط المحاور");string candidate=planName;int suffix=1;
 var existingNames=All<View>(d).Select(v=>v.Name).ToList();while(existingNames.Contains(candidate))candidate=planName+" "+(++suffix);
 view.Name=candidate;view.Scale=60;
 foreach(var id in new[]{BuiltInCategory.OST_Elev,BuiltInCategory.OST_Sections,BuiltInCategory.OST_Viewers,BuiltInCategory.OST_CLines}){
 var category=new ElementId(id);if(view.CanCategoryBeHidden(category))view.SetCategoryHidden(category,true);}
 foreach(Category cat in d.Settings.Categories)if(cat.CategoryType==CategoryType.Model&&view.CanCategoryBeHidden(cat.Id)&&!cat.Id.Equals(new ElementId(BuiltInCategory.OST_Grids)))view.SetCategoryHidden(cat.Id,true);
 d.Regenerate();}
 if(view==null)throw new Exception(T("Open a plan view first.","افتح مسقطًا أولاً."));
 var outer=new List<(Grid g,DatumEnds end,XYZ pt)>();
 foreach(var mg in All<MultiSegmentGrid>(d).Where(m=>names.Contains(m.Name))){
 var children=mg.GetGridIds().Select(id=>(Grid)d.GetElement(id)).ToList();
 foreach(var child in children)for(int i=0;i<2;i++){
 var tip=XY(child.Curve.GetEndPoint(i));
 if(children.Any(other=>other.Id!=child.Id&&(XY(other.Curve.GetEndPoint(0)).DistanceTo(tip)<1e-5||XY(other.Curve.GetEndPoint(1)).DistanceTo(tip)<1e-5)))continue;
 var end=i==0?DatumEnds.End0:DatumEnds.End1;
 outer.Add((child,end,tip));
 if(cfg.Bubbles>0){
 try{
 if(!child.HasBubbleInView(end,view))continue;
 bool show=cfg.Bubbles==1||cfg.Bubbles==i+2;
 if(child.IsBubbleVisibleInView(end,view)!=show){if(show)child.ShowBubbleInView(end,view);else child.HideBubbleInView(end,view);}
 }
 catch(Exception error) when(error is Autodesk.Revit.Exceptions.ArgumentException||error is Autodesk.Revit.Exceptions.InvalidOperationException){report.Add(mg.Name+T(" • check bubble"," • راجع الدائرة"));}
 }
 }}
 var straight=chosen.Where(g=>g.Curve is Line).ToArray();
 if(cfg.Bubbles>0)foreach(var g in chosen)foreach(var end in new[]{DatumEnds.End0,DatumEnds.End1}){
 if(!g.HasBubbleInView(end,view))continue;
 if(cfg.Bubbles==1||(cfg.Bubbles==2&&end==DatumEnds.End0)||(cfg.Bubbles==3&&end==DatumEnds.End1))g.ShowBubbleInView(end,view);else g.HideBubbleInView(end,view);}
 DimensionType ajDim=null;
 int count=0;
 var remaining=straight.ToList();
 while(remaining.Count>0){
 var dir=((Line)remaining[0].Curve).Direction;var normal=new XYZ(dir.Y,-dir.X,0);
 var family=remaining.Where(g=>Math.Abs(((Line)g.Curve).Direction.DotProduct(dir))>1-1e-10).OrderBy(g=>g.Curve.GetEndPoint(0).DotProduct(normal)).ToList();
 remaining.RemoveAll(family.Contains);if(family.Count<2)continue;
 var ends=family.SelectMany(g=>new[]{g.Curve.GetEndPoint(0).DotProduct(dir),g.Curve.GetEndPoint(1).DotProduct(dir)}).ToList();
 var lo=ends.Min();var hi=ends.Max();
 double bump=0;double lastCoord=double.NegativeInfinity;
 if(cfg.Align||cfg.Sheet)foreach(var g in family){
 double coord=g.Curve.GetEndPoint(0).DotProduct(normal);
 bump=coord-lastCoord<14*view.Scale/304.8?bump+17*view.Scale/304.8:0;lastCoord=coord;
 var c=g.GetCurvesInView(DatumExtentType.ViewSpecific,view).First();var start=c.GetEndPoint(0);var z=start-dir*start.DotProduct(dir);
 bool forward=(c.GetEndPoint(1)-start).DotProduct(dir)>0;
 foreach(var end in new[]{DatumEnds.End0,DatumEnds.End1})g.SetDatumExtentType(end,view,DatumExtentType.ViewSpecific);
 g.SetCurveInView(DatumExtentType.ViewSpecific,view,Line.CreateBound(z+dir*(forward?lo-bump:hi+bump),z+dir*(forward?hi+bump:lo-bump)));}
 if(cfg.Dimensions){
 void Dimension(IEnumerable<Grid> gs,double offset){
 var refs=new ReferenceArray();foreach(var g in gs)refs.Append(new Reference(g));
 var basePoint=dir*(hi+offset*view.Scale/304.8)+XYZ.BasisZ*view.GenLevel.Elevation;
 var line=Line.CreateBound(basePoint+normal*gs.First().Curve.GetEndPoint(0).DotProduct(normal),basePoint+normal*gs.Last().Curve.GetEndPoint(0).DotProduct(normal));
 var dim=d.Create.NewDimension(view,line,refs);
 if(cfg.Sheet){
 if(ajDim==null){
 var basis=dim.DimensionType;var label="AJ Grid 3.25 mm - "+basis.Id;
 ajDim=All<DimensionType>(d).FirstOrDefault(t=>t.Name==label);
 if(ajDim==null){ajDim=(DimensionType)basis.Duplicate(label);var size=ajDim.get_Parameter(BuiltInParameter.TEXT_SIZE);
 if(size!=null&&!size.IsReadOnly)size.Set(3.25/304.8);}
 }
 dim.ChangeTypeId(ajDim.Id);
 }
 count++;}
 var refsForSide=family.ToList();
 foreach(var tip in outer.Where(t=>t.g.Curve is Line l&&Math.Abs(l.Direction.DotProduct(dir))>1-1e-10&&Math.Abs(t.pt.DotProduct(dir)-hi)<.01)){
 if(!refsForSide.Any(g=>Math.Abs((g.Curve.GetEndPoint(0)-tip.pt).DotProduct(normal))<1e-5))refsForSide.Add(tip.g);
 }
 refsForSide=refsForSide.OrderBy(g=>g.Curve.GetEndPoint(0).DotProduct(normal)).ToList();
 Dimension(refsForSide,-25);if(refsForSide.Count>2)Dimension(new[]{refsForSide.First(),refsForSide.Last()},-12);
 }}
 d.Regenerate();
 report.Add(T("Dimension strings: ","سلاسل الأبعاد: ")+count);
 report.Add(T("Simple grids: ","المحاور البسيطة: ")+chosen.Length+T(" • segmented ends: "," • أطراف مركبة: ")+outer.Count);
 if(cfg.Sheet){
 var title=All<FamilySymbol>(d).FirstOrDefault(s=>s.Category!=null&&s.Category.Id.Equals(new ElementId(BuiltInCategory.OST_TitleBlocks)));
 var sheet=ViewSheet.Create(d,title?.Id??ElementId.InvalidElementId);sheet.Name=T("Grid layout","لوحة المحاور");
 int num=1;var taken=All<ViewSheet>(d).Select(s=>s.SheetNumber).ToList();while(taken.Contains("AJ-G"+num.ToString("00")))num++;sheet.SheetNumber="AJ-G"+num.ToString("00");
 var box=sheet.Outline;var center=new XYZ(box.Min.U+(box.Max.U-box.Min.U)*.435,(box.Max.V+box.Min.V)/2,0);
 var vp=Viewport.Create(d,sheet.Id,view.Id,center);d.Regenerate();
 for(int i=0;i<4;i++){var size=vp.GetBoxOutline().MaximumPoint-vp.GetBoxOutline().MinimumPoint;
 double k=Math.Max(size.X/(box.Max.U-box.Min.U),size.Y/(box.Max.V-box.Min.V));if(k<.80)break;
 view.Scale=(int)Math.Ceiling(view.Scale*k/.75/5)*5;d.Regenerate();vp.SetBoxCenter(center);}
 // Fit the title only after the view has reached its final paper scale.
 d.Regenerate();vp.SetBoxCenter(center);d.Regenerate();
 var lengthProperty=typeof(Viewport).GetProperty("LabelLineLength");
 var offsetProperty=typeof(Viewport).GetProperty("LabelOffset");
 if(lengthProperty?.CanWrite==true&&offsetProperty?.CanWrite==true){
 var bounds=vp.GetBoxOutline();
 double limit=Math.Min(bounds.MaximumPoint.X,box.Min.U+.81*(box.Max.U-box.Min.U));
 double titleLength=Math.Min(145/304.8,limit-bounds.MinimumPoint.X-12/304.8);
 if(titleLength>0){
 offsetProperty.SetValue(vp,new XYZ(0,-8/304.8,0));
 lengthProperty.SetValue(vp,titleLength);
 d.Regenerate();
 var labelBounds=vp.GetLabelOutline();
 if(labelBounds!=null&&labelBounds.MaximumPoint.X>limit){
 double shift=labelBounds.MaximumPoint.X-limit;
 if(shift<titleLength)lengthProperty.SetValue(vp,titleLength-shift);
 }
 }
 }else{
 // Older versions generate the default title length at viewport creation.
 d.Delete(vp.Id);d.Regenerate();
 vp=Viewport.Create(d,sheet.Id,view.Id,center);
 }
 report.Add(sheet.SheetNumber+" • 1:"+view.Scale);}
 }
 return string.Join("\n",report);
 }
}
}
