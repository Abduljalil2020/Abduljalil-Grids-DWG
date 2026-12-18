using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using Autodesk.Revit.DB;
using Autodesk.Revit.UI;
using Autodesk.Revit.Attributes;
namespace DirectCad {
public abstract class Tool:IExternalCommand {
 static string LocalError(string message)=>!AJLanguage.Arabic?message:message switch {
 "AutoCAD Core Console not found."=>"لم يتم العثور على مشغل أوتوكاد الأساسي.",
 "AutoCAD timed out."=>"انتهت مهلة تشغيل أوتوكاد.",
 "AutoCAD could not read the DWG. Check the drawing and AutoCAD licence."=>"تعذرت قراءة اللوحة. راجع الملف وترخيص أوتوكاد.",
 "Incomplete DWG read."=>"لم تكتمل قراءة اللوحة.",
 "Incomplete DWG model stream."=>"بيانات النموذج غير مكتملة.",
 "Block hierarchy too large or cyclic."=>"تداخل البلوكات كبير جدًا أو دائري.",
 "Incomplete entity record."=>"بيانات العنصر غير مكتملة.",
 "Drawing is too large. Select a smaller DWG."=>"اللوحة كبيرة جدًا. اختر ملفًا أصغر.",
 _=>message};
 protected const double M=1/.3048;
 protected static double N(string s){double n=double.Parse(s,NumberStyles.Float,CultureInfo.InvariantCulture);if(double.IsNaN(n)||double.IsInfinity(n))throw new Exception(AJLanguage.T("Invalid number","قيمة رقمية غير صالحة"));return n*M;}
 protected static T[] All<T>(Document d) where T:Element=>new FilteredElementCollector(d).OfClass(typeof(T)).Cast<T>().ToArray();
 protected abstract string Apply(Document d);
 public Result Execute(ExternalCommandData data,ref string message,ElementSet elements){
 var d=data.Application.ActiveUIDocument?.Document;
 if(d==null||d.IsFamilyDocument||d.IsReadOnly){TaskDialog.Show("Abduljalil-Grids-DWG",AJLanguage.T("Open an editable project.","افتح مشروعًا قابلًا للتعديل."));return Result.Cancelled;}
 try{using var tx=new Transaction(d,"Abduljalil-Grids-DWG - "+GetType().Name);tx.Start();var result=Apply(d);d.Regenerate();
 var confirm=new TaskDialog("Abduljalil-Grids-DWG"){MainInstruction=d.Title+" | "+AJLanguage.T(GetType().Name,"مراجعة المحاور"),MainContent=result+AJLanguage.T("\nApply these changes? You can Undo before saving.","\nهل تريد تطبيق التعديلات؟ يمكن التراجع قبل الحفظ."),CommonButtons=TaskDialogCommonButtons.Yes|TaskDialogCommonButtons.Cancel,DefaultButton=TaskDialogResult.Cancel};
 if(confirm.Show()!=TaskDialogResult.Yes){tx.RollBack();return Result.Cancelled;}
 return tx.Commit()==TransactionStatus.Committed?Result.Succeeded:Result.Cancelled;
 }catch(OperationCanceledException){return Result.Cancelled;}catch(Exception e){TaskDialog.Show("Abduljalil-Grids-DWG",AJLanguage.T("Changes cancelled.\n","أُلغيت التعديلات.\n")+LocalError(e.Message));return Result.Cancelled;}
 }
}
[Transaction(TransactionMode.Manual)]public class Grids:Tool {
 protected override string Apply(Document d){
 var rows=Preview.Pick(true);
 return Create(d,rows);} public static string Create(Document d,string[][] rows){ var type=All<GridType>(d).First().Id;SketchPlane plane=null;
 var existing=All<Grid>(d);var names=new List<string>();
 foreach(var group in rows.GroupBy(x=>x[0],StringComparer.OrdinalIgnoreCase)){
 if(existing.Any(g=>string.Equals(g.Name,group.Key,StringComparison.OrdinalIgnoreCase)))throw new Exception(AJLanguage.T("Existing grid: ","محور موجود بالفعل: ")+group.Key);
 var loop=new CurveLoop();XYZ last=null;
 foreach(var x in group){var p=new XYZ(N(x[1]),N(x[2]),0);var q=new XYZ(N(x[3]),N(x[4]),0);
 if(last!=null&&last.DistanceTo(p)>1e-6)throw new Exception(AJLanguage.T("Disconnected segments: ","أجزاء غير متصلة للمحور: ")+group.Key);
 var start=last??p;double b=x.Length>5?double.Parse(x[5],CultureInfo.InvariantCulture):0;
if(Math.Abs(b)<1e-10)loop.Append(Line.CreateBound(start,q));
else{var diff=q-start;var mid=(start+q)*.5+new XYZ(diff.Y,-diff.X,0)*(.5*b);loop.Append(Arc.Create(start,q,mid));}
last=q;}
 if(group.Count()==1){var g=loop.First() is Arc arc?Grid.Create(d,arc):Grid.Create(d,(Line)loop.First());g.Name=group.Key;}
 else{plane??=SketchPlane.Create(d,Plane.CreateByNormalAndOrigin(XYZ.BasisZ,XYZ.Zero));var g=(MultiSegmentGrid)d.GetElement(MultiSegmentGrid.Create(d,type,loop,plane.Id));g.Name=group.Key;d.Regenerate();if(g.GetGridIds().Count!=group.Count())throw new Exception(AJLanguage.T("Check segments: ","راجع أجزاء المحور: ")+group.Key);}
 names.Add(group.Key);}
 return names.Count+AJLanguage.T(" grids in metres from internal origin:\n"," محورًا بالمتر من الأصل الداخلي:\n")+string.Join(", ",names);
 }}

}
