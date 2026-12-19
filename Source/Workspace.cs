using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.RegularExpressions;
using F=System.Windows.Forms;
using G=System.Drawing;
namespace DirectCad {
public class Choices {
 public bool ElevationEnds=true;
 public bool Compare,Update,Align,Dimensions,Sheet,Export,Only,Labels=true,CadDims;
 public int Bubbles,ElevationHeads=1;
 public string Output;
 public double Tolerance=5;
}
public partial class Preview {
 public Choices Settings=new();
 readonly string[] raw;
 readonly string source;
 readonly List<(F.Button button,string en,string ar)> tools=new();
 readonly F.ToolTip tips=new();
 bool windowMode;
 G.Point? drag;
 G.Rectangle selection;
 void Tools(){
 void Button(string en,string ar,int x,int w,EventHandler handler){
 var b=new F.Button();b.SetBounds(x,675,w,40);Controls.Add(b);tools.Add((b,en,ar));b.Click+=handler;
 }
 Button("Layers","الطبقات",16,120,(s,e)=>Layers());
 Button("Select area","تحديد منطقة",142,135,(s,e)=>{
 if(unit.SelectedIndex<0){F.MessageBox.Show(T("Choose units first.","اختر الوحدة أولاً."));return;}
 windowMode=!windowMode;canvas.Cursor=windowMode?F.Cursors.Cross:F.Cursors.Default;
 if(windowMode)hint.Text=T("Drag a rectangle across the axes to select. Orange and uncertain rows remain off.","اسحب مستطيلاً يقطع المحاور المطلوبة. تظل الصفوف غير المؤكدة دون تحديد.");else Hint();
 });
 Button("Rename","تسمية",283,125,(s,e)=>RenameAxes());
 Button("Duplicates","التكرارات",414,135,(s,e)=>Duplicates());
 Button("Output & sheets","خيارات الإخراج",555,202,(s,e)=>OutputOptions());
 Button("Check for Updates","التحقق من التحديثات",763,272,async(s,e)=>{
 var button=(F.Button)s;button.Enabled=false;
 try{
 using var client=new HttpClient{Timeout=TimeSpan.FromSeconds(15)};
 client.DefaultRequestHeaders.UserAgent.ParseAdd("AbduljalilGrids/"+GridVersion.Number);
 string json=await client.GetStringAsync("https://api.github.com/repos/Abduljalil2020/Abduljalil-Grids-DWG/releases/latest");
 var latest=Version.Parse(Regex.Match(json,"\"tag_name\"\\s*:\\s*\"v?([0-9]+\\.[0-9]+\\.[0-9]+)\"").Groups[1].Value);
 if(IsDisposed)return;
 var msg=T("Installed","المثبت")+"  v"+GridVersion.Display+"\n"+T("Latest release","أحدث إصدار منشور")+"  v"+latest;
 int cmp=latest.CompareTo(Version.Parse(GridVersion.Number));
 if(cmp>0){if(F.MessageBox.Show(msg+"\n"+T("Open download page?","فتح صفحة التحميل؟"),GridVersion.Title,F.MessageBoxButtons.YesNo)==F.DialogResult.Yes)
 System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/Abduljalil2020/Abduljalil-Grids-DWG/releases/latest"){UseShellExecute=true});}
 else F.MessageBox.Show(msg+"\n"+(cmp==0?T("Up to date","الإصدار محدث"):T("Local build ahead of release","نسخة محلية أحدث من المنشور")));
 }catch{if(!IsDisposed)F.MessageBox.Show(T("Could not check GitHub. Try again later.","تعذر الاتصال بجيت هب. حاول لاحقًا."));}finally{if(!IsDisposed)button.Enabled=true;}
 });
 canvas.MouseDown+=(s,e)=>{if(windowMode&&e.Button==F.MouseButtons.Left){drag=e.Location;canvas.Capture=true;}};
 canvas.MouseMove+=(s,e)=>{if(drag is G.Point p){selection=G.Rectangle.FromLTRB(Math.Min(p.X,e.X),Math.Min(p.Y,e.Y),Math.Max(p.X,e.X),Math.Max(p.Y,e.Y));canvas.Invalidate();}};
 canvas.MouseUp+=(s,e)=>{if(!drag.HasValue)return;
 canvas.Capture=false;drag=null;windowMode=false;canvas.Cursor=F.Cursors.Default;
 if(selection.Width>2&&selection.Height>2&&table.Rows.Count>0)SelectWindow(selection);
 canvas.Invalidate();if(unit.SelectedIndex>=0)Hint();};
 canvas.Paint+=(s,e)=>{if(drag.HasValue)e.Graphics.DrawRectangle(G.Pens.Gold,selection);};
 }
 public void SelectWindow(G.Rectangle rect){
 var p=Plan;double x=p.X+p.W/2,y=p.Y+p.H/2,k=Math.Min(410/Math.Max(.000001,p.W),370/Math.Max(.000001,p.H));
 for(int i=0;i<p.Axes.Count;i++){
 var a=p.Axes[i];var pts=a.Sample().Select(t=>new G.PointF((float)(250+(t.X-x)*k),(float)(225-(t.Y-y)*k))).ToArray();
 using var path=new G.Drawing2D.GraphicsPath();path.AddLines(pts);using var pen=new G.Pen(G.Color.Black,1);path.Widen(pen);
 using var region=new G.Region(path);
 table.Rows[i].Cells[0].Value=!a.Gap&&!a.Inferred&&region.IsVisible(rect);
 }}
 F.Form Dialog(string title,int height){
 var f=new F.Form{Text=title,ClientSize=new G.Size(660,height),FormBorderStyle=F.FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=F.FormStartPosition.CenterParent,RightToLeft=AJLanguage.Arabic?F.RightToLeft.Yes:F.RightToLeft.No,RightToLeftLayout=AJLanguage.Arabic};
 var ok=new F.Button{Text=T("Apply","تطبيق"),DialogResult=F.DialogResult.OK};ok.SetBounds(492,height-55,150,38);f.Controls.Add(ok);f.AcceptButton=ok;
 var back=new F.Button{Text=T("Cancel","إلغاء"),DialogResult=F.DialogResult.Cancel};back.SetBounds(336,height-55,150,38);f.Controls.Add(back);f.CancelButton=back;return f;
 }
 static C Put<C>(F.Form f,C c,int x,int y,int w,int h=29)where C:F.Control{c.SetBounds(x,y,w,h);f.Controls.Add(c);return c;}
 void Layers(){
 using var f=Dialog(T("Source layers • none checked = all","طبقات المصدر • دون تحديد = الكل"),455);
 var items=raw.Skip(1).Select(l=>l.Split('|')).Where(r=>r.Length==11).ToList();
 int Kind(string t)=>t=="LINE"?0:t=="CIRCLE"?1:t.EndsWith("TEXT")?2:-1;
 var lists=new List<F.CheckedListBox>();
 for(int i=0;i<3;i++){
 Put(f,new F.Label{Text=new[]{T("Grid lines","خطوط المحاور"),T("Bubbles","الدوائر"),T("Labels","التسميات")}[i]},14+i*215,15,205);
 var box=Put(f,new F.CheckedListBox{CheckOnClick=true,HorizontalScrollbar=true},14+i*215,44,205,258);
 box.Items.AddRange(items.Where(a=>Kind(a[0])==i).Select(a=>a[1]).Distinct().OrderBy(a=>a).Cast<object>().ToArray());lists.Add(box);}
 var one=Put(f,new F.CheckBox{Text=T("Include one-ended labels for review","اقتراح محاور بتسمية عند طرف واحد")},15,306,610);
 var anon=Put(f,new F.CheckBox{Text=T("Propose unnamed segments on selected line layers","اقتراح الأجزاء غير المسماة في طبقات الخطوط المحددة")},15,338,610);
 Put(f,new F.Label{Text=T("Applying resets the group and edited names.","التطبيق يعيد ضبط المجموعة والأسماء المعدلة.")},15,375,625);
 if(f.ShowDialog(this)!=F.DialogResult.OK)return;
 var sets=lists.Select(b=>new HashSet<string>(b.CheckedItems.Cast<string>())).ToList();
 if(anon.Checked&&sets[0].Count==0){F.MessageBox.Show(T("Select grid line layers.","حدد طبقات خطوط المحاور."));return;}
 try{
 var filtered=raw.Where(l=>{var r=l.Split('|');int j=Kind(r[0]);return j<0||sets[j].Count==0||sets[j].Contains(r[1]);}).ToArray();
 var next=new Scan(filtered,true,one.Checked,anon.Checked);
 if(next.Plans.Count==0){F.MessageBox.Show(T("No matches. Try different layers.","لا توجد نتائج. جرّب طبقات أخرى."));return;}
 switching=true;scan=next;options.Items.Clear();options.Items.AddRange(scan.Plans.Cast<object>().ToArray());options.SelectedIndex=0;switching=false;RefreshRows();
 }catch(Exception ex){switching=false;F.MessageBox.Show(ex.Message);}
 }
 void RenameAxes(){
 using var f=Dialog(T("Rename selected grids","تسمية المحاور المحددة"),248);
 var mode=Put(f,new F.ComboBox{DropDownStyle=F.ComboBoxStyle.DropDownList},18,20,620);
 mode.Items.AddRange(new[]{T("Vertical A, B… / Horizontal 1, 2…","الرأسي حروف والأفقي أرقام"),T("Vertical 1, 2… / Horizontal A, B…","الرأسي أرقام والأفقي حروف"),T("Restore suggested names","استعادة الأسماء المقترحة")});mode.SelectedIndex=0;
 Put(f,new F.Label{Text=T("Prefix","بادئة")},18,75,150);var prefix=Put(f,new F.TextBox(),195,73,340);
 Put(f,new F.Label{Text=T("Start at (1 = A)","البداية (1 = A)")},18,120,165);var start=Put(f,new F.NumericUpDown{Minimum=1,Maximum=9999,Value=1},195,118,145);
 if(f.ShowDialog(this)!=F.DialogResult.OK)return;
 int v=(int)start.Value,h=v;
 foreach(F.DataGridViewRow r in table.Rows)if(Equals(r.Cells[0].Value,true)){
 var a=Plan.Axes[r.Index];int n=a.Vertical?v++:h++;string letters="";
 for(int m=n;m>0;m=(m-1)/26)letters=(char)('A'+(m-1)%26)+letters;
 r.Cells[1].Value=mode.SelectedIndex==2?a.Name:prefix.Text+(a.Vertical==(mode.SelectedIndex==0)?letters:n.ToString());}canvas.Invalidate();
 }
 public static bool Near(Axis a,Axis b,double tol){
 var p=a.Sample().ToArray();var q=b.Sample().ToArray();
 if(p[0].D(q[0])>tol&&p[0].D(q[q.Length-1])>tol)return false;
 bool Match(Pt[] s,Pt[] t)=>s.All(x=>t.Zip(t.Skip(1),(u,v)=>{
 double dx=v.X-u.X,dy=v.Y-u.Y,k=Math.Max(0,Math.Min(1,((x.X-u.X)*dx+(x.Y-u.Y)*dy)/Math.Max(1e-20,dx*dx+dy*dy)));
 return x.D(new Pt(u.X+k*dx,u.Y+k*dy));}).Min()<=tol);
 return Match(p,q)&&Match(q,p);
 }
 void Duplicates(){
 if(unit.SelectedIndex<0){F.MessageBox.Show(T("Select units first.","اختر الوحدة أولاً."));return;}
 using var f=Dialog(T("Compare geometry","فحص التطابق الهندسي"),145);
 Put(f,new F.Label{Text=T("Tolerance (mm)","السماحية (مم)")},18,24,290);
 var n=Put(f,new F.NumericUpDown{Maximum=1000,DecimalPlaces=2,Value=(decimal)Settings.Tolerance},320,20,200);
 if(f.ShowDialog(this)!=F.DialogResult.OK)return;Settings.Tolerance=(double)n.Value;
 var pairs=new List<string>();for(int i=0;i<table.Rows.Count;i++)for(int j=0;j<i;j++)if(Near(Plan.Axes[i],Plan.Axes[j],Settings.Tolerance/1000/Scale)){
 pairs.Add(table.Rows[j].Cells[1].Value+" ↔ "+table.Rows[i].Cells[1].Value);table.Rows[i].Cells[3].Value=T("Duplicate?","مكرر؟");}
 F.MessageBox.Show(pairs.Count==0?T("No matches","لا يوجد تطابق"):string.Join("\n",pairs.Take(40)),GridVersion.Title);
 }
 void AcceptButtonText(){
 var primary=Controls.OfType<F.Button>().FirstOrDefault(b=>b.Tag as string=="apply");
 if(primary!=null)primary.Text=Settings.Only?T("Export DWG","تصدير كاد"):Settings.Compare?T("Compare","مقارنة"):T("Review in Revit","مراجعة في ريفيت");
 }
 void OutputOptions(){
 using var f=Dialog(T("Output and review","الإخراج والمراجعة"),524);
 var mode=Put(f,new F.ComboBox{DropDownStyle=F.ComboBoxStyle.DropDownList},18,15,620);
 mode.Items.AddRange(new[]{T("Revit only","ريفيت فقط"),T("Clean DWG only • red Axes","كاد نظيف فقط • المحاور حمراء على طبقة Axes"),T("Revit + clean DWG • red Axes","ريفيت وكاد نظيف • المحاور حمراء على طبقة Axes")});mode.SelectedIndex=Settings.Only?1:Settings.Export?2:0;
 F.CheckBox Check(string en,string ar,int y,bool v)=>Put(f,new F.CheckBox{Text=T(en,ar),Checked=v},18,y,620);
 var labels=Check("DWG • bubbles and names","كاد • الدوائر والتسميات",55,Settings.Labels);
 var dims=Check("DWG • chain and overall dimensions","كاد • الأبعاد المتسلسلة والإجمالية",90,Settings.CadDims);
 var compare=Check("Compare with the model (report only)","مقارنة بالموديل فقط",125,Settings.Compare);
 var update=Check("Update matched straight grids after review","تحديث المحاور المستقيمة المطابقة بعد المراجعة",160,Settings.Update);
 var align=Check("Align straight ends in plan","محاذاة نهايات المحاور المستقيمة في المسقط",195,Settings.Align);
 var dim=Check("Revit • chain and overall dimensions","ريفيت • الأبعاد المتسلسلة والإجمالية",230,Settings.Dimensions);
 var sheet=Check("Create grid plan and sheet","إنشاء مسقط ولوحة محاور",265,Settings.Sheet);
 var bubbles=Put(f,new F.ComboBox{DropDownStyle=F.ComboBoxStyle.DropDownList},235,308,403);
 Put(f,new F.Label{Text=T("Plan bubbles","دوائر المسقط")},18,308,210);
 bubbles.Items.AddRange(new[]{T("Keep bubbles","عدم تغيير الدوائر"),T("Both ends","الطرفان"),T("Start","البداية"),T("End","النهاية"),T("Hide both","إخفاء الطرفين")});bubbles.SelectedIndex=Settings.Bubbles;
 var elevations=Check("Align grid ends in cardinal elevations","محاذاة نهايات المحاور في الواجهات الأربع",339,Settings.ElevationEnds);
 var heads=Put(f,new F.ComboBox{DropDownStyle=F.ComboBoxStyle.DropDownList},235,375,403);
 Put(f,new F.Label{Text=T("Elevation bubbles","دوائر الواجهات")},18,375,210);
 heads.Items.AddRange(new[]{T("Keep bubbles","عدم تغيير الدوائر"),T("Both ends","الطرفان"),T("Top","أعلى"),T("Bottom","أسفل"),T("Hide both","إخفاء الطرفين")});
 heads.SelectedIndex=Settings.ElevationHeads;heads.Enabled=elevations.Checked;
 elevations.CheckedChanged+=(s,e)=>heads.Enabled=elevations.Checked;
 Put(f,new F.Label{Text=T("Updates may move constrained elements. Review on a copy first.","قد تتحرك عناصر مرتبطة عند التحديث. اختبر على نسخة أولاً.")},18,413,620,42);
 #if EXPORTER
 mode.Enabled=false;
 foreach(F.Control control in f.Controls)if(control.Top>=125&&control.Top<465)control.Visible=false;
#endif
 if(f.ShowDialog(this)!=F.DialogResult.OK)return;
 if(compare.Checked&&update.Checked){F.MessageBox.Show(T("Choose comparison or update.","اختر المقارنة أو التحديث."));return;}
 Settings=new Choices{ElevationHeads=heads.SelectedIndex,ElevationEnds=elevations.Checked,Export=mode.SelectedIndex>0,Only=mode.SelectedIndex==1,Labels=labels.Checked,CadDims=dims.Checked,Compare=compare.Checked,Update=update.Checked,Align=align.Checked,Dimensions=dim.Checked,Sheet=sheet.Checked,Bubbles=bubbles.SelectedIndex,Tolerance=Settings.Tolerance};
 AcceptButtonText();
 }
}
}
