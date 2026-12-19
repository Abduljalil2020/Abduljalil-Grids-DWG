using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
#if !EXPORTER
using Autodesk.Revit.UI;
using Autodesk.Revit.DB;
using Autodesk.Revit.Attributes;
#endif
using F=System.Windows.Forms;
using G=System.Drawing;
namespace DirectCad{
public partial class Preview:F.Form{
 static string T(string en,string ar)=>AJLanguage.T(en,ar);
 readonly List<F.Label> captions=new();
 bool switching;
 string Parts(Axis a)=>AJLanguage.Arabic?$"المحور {a.Original}  |  الأجزاء {a.P.Count-1}":a.Original+" / "+(a.P.Count-1);
 string Status(Axis a)=>a.Inferred?T("Verify","تحقق"):a.Gap?T("Gap - check","فجوة - راجع"):a.Name!=a.Original?T("Renamed","اسم جديد"):a.Bulges.Any(b=>b!=0)?T("Arc","قوس"):"";
 void Hint(){
 var gaps=string.Join(", ",Plan.Axes.Where(a=>a.Gap).Select(a=>a.Name));
 hint.Text=T($"Size {S(Plan.W*Scale)} × {S(Plan.H*Scale)} m. Origin {S(Center.X)}, {S(Center.Y)}. Hover over Source / parts for the layer.",$"الأبعاد \u200e{S(Plan.W*Scale)} × {S(Plan.H*Scale)} م. الأصل \u200e{S(Center.X)}, {S(Center.Y)}. مرّر المؤشر فوق المصدر لمعرفة الطبقة.")+
 (gaps==""?"":"\n"+T("Gaps (off by default): ","محاور بها فجوات وغير محددة افتراضيًا: ")+gaps+T(" — review the orange rows before including."," — راجع الصفوف البرتقالية قبل اختيارها."));
 }
 readonly F.ComboBox options=new(),unit=new(),origin=new();
 readonly F.DataGridView table=new();
 readonly F.Label hint=new();
 readonly F.Panel canvas=new();
 Scan scan;readonly bool grid;
 public string[][] Rows;
 static string S(double x)=>x.ToString("0.########",CultureInfo.InvariantCulture);
 new double Scale=>new[]{1d,.001,.01,.0254,.3048}[unit.SelectedIndex];
 Plan Plan=>scan.Plans[options.SelectedIndex];
 Section Sec=>scan.Sections[options.SelectedIndex];
 Pt Center=>origin.SelectedIndex==1?new Pt(0,0):new Pt(Plan.X+Plan.W/2,Plan.Y+Plan.H/2);
 public Preview(Scan data,bool isGrid,string file){
 using(var stream=GridLogo.Open())using(var icon=new System.Drawing.Icon(stream,32,32))Icon=(System.Drawing.Icon)icon.Clone();
 grid=isGrid;scan=data;raw=data.Raw;source=file;
 Text=GridVersion.Title+"  |  "+Path.GetFileName(file)+"    "+data.Stats;ClientSize=new G.Size(1050,730);StartPosition=F.FormStartPosition.CenterScreen;FormBorderStyle=F.FormBorderStyle.FixedDialog;MaximizeBox=false;AutoScaleMode=F.AutoScaleMode.Dpi;
 void Add(F.Control c,int x,int y,int w,int h){Controls.Add(c);c.SetBounds(x,y,w,h);}
 void Label(string title,int x,int y,int w){var l=new F.Label{Text=title};captions.Add(l);Add(l,x,y,w,23);}
 Label(grid?"Auto Detect | Grid group, layers and extents":"Vertical dimension chain / layer and span",16,14,580);
 Label("DWG unit  (INSUNITS = "+data.Unit+")",618,14,200);Label(grid?"Placement":"Y of project zero in CAD",826,14,210);
 foreach(var box in new[]{options,unit,origin})box.DropDownStyle=F.ComboBoxStyle.DropDownList;
 Add(options,16,39,590,30);Add(unit,618,39,194,30);Add(origin,826,39,209,30);
 unit.Items.AddRange(new object[]{"Metres","Millimetres","Centimetres","Inches","Feet"});
 if(grid&&data.Unit=="4")unit.SelectedIndex=1;
 if(grid){options.Items.AddRange(scan.Plans.Cast<object>().ToArray());origin.Items.AddRange(new object[]{"Centre on internal origin","Keep DWG coordinates"});origin.SelectedIndex=0;}
 else options.Items.AddRange(data.Sections.Cast<object>().ToArray());
 if(!grid&&options.Items.Count==0)throw new Exception("No vertical dimension chain found. Use a section with native vertical DIMENSION entities.");
 Add(hint,16,79,1010,46);
 Add(canvas,16,128,500,455);canvas.BackColor=G.Color.FromArgb(24,40,54);canvas.Paint+=Draw;
 Add(table,528,128,507,455);table.AllowUserToAddRows=false;table.AllowUserToDeleteRows=false;table.RowHeadersVisible=false;table.AutoSizeColumnsMode=F.DataGridViewAutoSizeColumnsMode.Fill;
 table.Columns.Add(new F.DataGridViewCheckBoxColumn{HeaderText="Use",FillWeight=36});table.Columns.Add("name","Revit name");table.Columns.Add("value",grid?"Source / parts":"Height (m)");table.Columns.Add("status",grid?"Review":"CAD Y");
 foreach(F.DataGridViewColumn col in table.Columns)col.SortMode=F.DataGridViewColumnSortMode.NotSortable;
 table.Columns[2].ReadOnly=true;table.Columns[3].ReadOnly=true;
 table.CellValueChanged+=(o,e)=>canvas.Invalidate();table.CurrentCellDirtyStateChanged+=(o,e)=>{if(table.IsCurrentCellDirty&&table.CurrentCell is F.DataGridViewCheckBoxCell)table.CommitEdit(F.DataGridViewDataErrorContexts.Commit);};
 Label("",285,600,415);captions[3].Height=48;
 var about=new F.Button{Text="About"};Add(about,16,595,120,46);about.Click+=(s,e)=>{var path=Path.Combine(Path.GetDirectoryName(typeof(Preview).Assembly.Location),"About.html");if(File.Exists(path))System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path){UseShellExecute=true});else F.MessageBox.Show(GridVersion.Title+"\n"+T("Review DWG grids and export a new drawing with AutoCAD Core Console.","راجع المحاور وصدّر لوحة جديدة باستخدام أوتوكاد."));};var ok=new F.Button{Text="Review in Revit",Tag="apply"};var cancel=new F.Button{Text="Cancel",DialogResult=F.DialogResult.Cancel};Add(ok,844,595,190,46);Add(cancel,718,595,114,46);CancelButton=cancel;ok.Click+=(o,e)=>Accept();
 #if EXPORTER
 Settings.Only=Settings.Export=true;
#endif
 var lang=new F.Button();Add(lang,145,595,130,46);
 var stats=new F.Label();Add(stats,16,645,1019,20);
 Tools();var lefts=Controls.Cast<F.Control>().ToDictionary(c=>c,c=>c.Left);
 options.FormattingEnabled=true;
 options.Format+=(sender,e)=>{if(e.ListItem is Plan p && AJLanguage.Arabic)
 e.Value=$"الطبقة \u200e{p.Layer}\u200f   |   العدد {p.Axes.Count}   |   \u200eX {p.X:0.###}   Y {p.Y:0.###}   |   {p.W:0.##} × {p.H:0.##}";};
 void Translate(){
 if(!grid)return;
 switching=true;table.EndEdit();foreach(var t in tools)t.button.Text=T(t.en,t.ar);
 var rtl=AJLanguage.Arabic?F.RightToLeft.Yes:F.RightToLeft.No;
 SuspendLayout();
 int first=table.FirstDisplayedScrollingRowIndex;
 foreach(var pair in lefts){
 var c=pair.Key;
 c.Left=AJLanguage.Arabic?ClientSize.Width-pair.Value-c.Width:pair.Value;
 c.RightToLeft=c==canvas?F.RightToLeft.No:rtl;
 }
 Text=GridVersion.Title+"  |  "+Path.GetFileName(file);
 stats.Text=AJLanguage.Arabic?data.Stats.Replace("Blocks","البلوكات").Replace("Open polylines","الخطوط المتعددة المفتوحة").Replace("Unsupported items","العناصر غير المدعومة"):data.Stats;
 about.Text=T("About","عن الأداة");
 int group=options.SelectedIndex;
 options.Items.Clear();options.Items.AddRange(scan.Plans.Cast<object>().ToArray());options.SelectedIndex=group;
 if(first>=0)table.FirstDisplayedScrollingRowIndex=first;
 ResumeLayout();
 captions[0].Text=T("Auto Detect | Grid group, layers and extents","اكتشاف تلقائي | مجموعة المحاور والطبقات والأبعاد");
 captions[1].Text=T("DWG unit (INSUNITS = "+data.Unit+")","وحدة الرسم (رمز الملف "+data.Unit+")");
 captions[2].Text=T("Placement","موضع المحاور");
 captions[3].Text=T("Changing group, units or placement resets edits.","تغيير المجموعة أو الوحدة أو الموضع يعيد ضبط التعديلات.");
 lang.Text=T("العربية","English");ok.Text=Settings.Only?T("Export DWG","تصدير كاد"):T("Review in Revit","مراجعة في ريفيت");cancel.Text=T("Cancel","إلغاء");AcceptButtonText();
 var headers=AJLanguage.Arabic?new[]{"اختيار","اسم المحور","المصدر / الأجزاء","مراجعة"}:new[]{"Use","Revit name","Source / parts","Review"};
 for(int i=0;i<4;i++)table.Columns[i].HeaderText=headers[i];
 int ui=unit.SelectedIndex,oi=origin.SelectedIndex;
 unit.Items.Clear();unit.Items.AddRange(AJLanguage.Arabic?new string[]{"متر","ملليمتر","سنتيمتر","بوصة","قدم"}:new string[]{"Metres","Millimetres","Centimetres","Inches","Feet"});unit.SelectedIndex=ui;
 origin.Items.Clear();origin.Items.AddRange(AJLanguage.Arabic?new string[]{"توسيط عند الأصل الداخلي","الاحتفاظ بإحداثيات الكاد"}:new string[]{"Centre on internal origin","Keep DWG coordinates"});origin.SelectedIndex=oi;
 switching=false;
 if(ui<0)hint.Text=T("Select the actual drawing unit.","اختر وحدة الرسم الفعلية.");else if(options.SelectedIndex>=0){Hint();for(int i=0;i<table.Rows.Count;i++){var a=Plan.Axes[i];table.Rows[i].Cells[2].Value=Parts(a);table.Rows[i].Cells[3].Value=Status(a);table.Rows[i].Cells[2].ToolTipText=T("DWG layer: ","طبقة الكاد: ")+a.SourceLayer;}}
 }
 lang.Click+=(s,e)=>{AJLanguage.Switch();Translate();};Translate();
 options.SelectedIndexChanged+=(o,e)=>{if(switching)return;if(!grid){origin.Items.Clear();foreach(var y in Sec.Ys)origin.Items.Add(S(y));origin.SelectedIndex=Sec.Ys.IndexOf(Sec.Zero);}RefreshRows();};
 unit.SelectedIndexChanged+=(o,e)=>RefreshRows();origin.SelectedIndexChanged+=(o,e)=>RefreshRows();if(options.Items.Count>0)options.SelectedIndex=0;else hint.Text=T("No automatic match. Choose Layers to review unnamed lines.","لم يتم التعرف تلقائيًا. اختر الطبقات لمراجعة الخطوط.");
 }
 void RefreshRows(){
 if(switching)return;table.Rows.Clear();canvas.Invalidate();hint.Text=T("Choose the actual drawing unit. Verify the scale independently of the DWG header.","اختر وحدة الرسم الفعلية وراجع المقياس مع بُعد معروف.");
 if(options.SelectedIndex<0||unit.SelectedIndex<0||origin.SelectedIndex<0)return;
 if(grid){
 Hint();
 foreach(var a in Plan.Axes){var i=table.Rows.Add(!a.Gap&&!a.Inferred,a.Name,Parts(a),Status(a));table.Rows[i].Cells[2].ToolTipText=T("DWG layer: ","طبقة الكاد: ")+a.SourceLayer;if(a.Gap||a.Inferred)table.Rows[i].DefaultCellStyle.BackColor=G.Color.Moccasin;}
 }else{
 hint.Text="Candidate chain only. Confirm this is a section, not plan dimensions. Verify zero and edit the suggested names.\nHeights are calculated from dimension endpoints, not overridden text.";
 foreach(var y in Sec.Ys){double z=(y-Sec.Ys[origin.SelectedIndex])*Scale;table.Rows.Add(true,"DWG "+S(z)+" m",S(z),S(y));}
 }
 }
 void Draw(object o,F.PaintEventArgs e){
 if(options.SelectedIndex<0)return;var g=e.Graphics;g.SmoothingMode=G.Drawing2D.SmoothingMode.AntiAlias;
 if(grid){
 var labels=new List<G.RectangleF>();var p=Plan;double w=p.W,h=p.H,cx=p.X+w/2,cy=p.Y+h/2,k=Math.Min(410/Math.Max(.000001,w),370/Math.Max(.000001,h));
 G.PointF Map(Pt a)=>new G.PointF((float)(250+(a.X-cx)*k),(float)(225-(a.Y-cy)*k));
 for(int i=0;i<p.Axes.Count;i++){var a=p.Axes[i];var pts=a.Sample().Select(Map).ToArray();bool active=i>=table.Rows.Count||Equals(table.Rows[i].Cells[0].Value,true);g.DrawLines(a.Gap||a.Inferred?G.Pens.Orange:active?G.Pens.LightSkyBlue:G.Pens.SlateGray,pts);var q=a.Vertical?pts.OrderBy(t=>t.Y).First():pts.OrderBy(t=>t.X).First();var label=i<table.Rows.Count?Convert.ToString(table.Rows[i].Cells[1].Value):a.Name;var size=g.MeasureString(label,Font);
 var box=new G.RectangleF(q.X-(a.Vertical?size.Width/2:size.Width+9),q.Y-(a.Vertical?size.Height+5:size.Height/2),size.Width,size.Height);
 while(labels.Any(r=>r.IntersectsWith(box))&&box.Top>1&&box.Bottom<canvas.Height-1)box.Y+=a.Vertical?-size.Height:size.Height;
 box.Y=Math.Max(0,Math.Min(canvas.Height-size.Height,box.Y));labels.Add(box);
 g.DrawString(label,Font,G.Brushes.White,box.Location);}
 }else if(origin.SelectedIndex>=0){
 var s=Sec;int i=0;foreach(var y in s.Ys){float h=(float)(423-385*(y-s.Ys[0])/(s.Ys.Last()-s.Ys[0]));var pen=y==s.Ys[origin.SelectedIndex]?G.Pens.Orange:G.Pens.LightSkyBlue;g.DrawLine(pen,25,h,320,h);float t=(float)(423-385.0*i++/(s.Ys.Count-1));g.DrawLine(pen,320,h,362,t);g.DrawString(unit.SelectedIndex<0?S(y):S((y-s.Ys[origin.SelectedIndex])*Scale)+" m",Font,G.Brushes.White,368,t-8);}
 }
 }
 void Accept(){
 table.EndEdit();var rows=new List<string[]>();var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);bool gap=false;
 for(int i=0;i<table.Rows.Count;i++){var c=table.Rows[i].Cells;if(!Equals(c[0].Value,true))continue;var name=(c[1].Value?.ToString()??"").Trim();
 if(name==""||!names.Add(name)){F.MessageBox.Show(T("Use unique non-empty names.","أدخل أسماء غير مكررة ولا تترك اسمًا فارغًا."));return;}
 if(!grid){rows.Add(new[]{name,c[2].Value.ToString()});continue;}
 var a=Plan.Axes[i];gap|=a.Gap;
 for(int j=1;j<a.P.Count;j++){var p=a.P[j-1];var q=a.P[j];rows.Add(new[]{name,S((p.X-Center.X)*Scale),S((p.Y-Center.Y)*Scale),S((q.X-Center.X)*Scale),S((q.Y-Center.Y)*Scale),a.Bulges[j-1].ToString("R",CultureInfo.InvariantCulture)});}
 }
 if(rows.Count==0){F.MessageBox.Show(T("Choose units and select at least one row.","اختر الوحدة وحدد محورًا واحدًا على الأقل."));return;}
 if(grid&&scan.Unit=="4"&&unit.SelectedIndex!=1){
 var msg=T("DWG header indicates millimetres. Your selection gives ","ملف الكاد يشير إلى الملليمتر. الأبعاد بالوحدة المختارة ")+S(Plan.W*Scale)+" × "+S(Plan.H*Scale)+T(" m. Continue with this override?"," متر. هل تريد تجاهل وحدة الملف والمتابعة؟");
 if(F.MessageBox.Show(msg,GridVersion.Title,F.MessageBoxButtons.YesNo,F.MessageBoxIcon.Warning,F.MessageBoxDefaultButton.Button2)!=F.DialogResult.Yes)return;
 }
 if(gap&&F.MessageBox.Show(T("Include the inferred straight connection across the orange gap?","هل تريد توصيل الفجوة البرتقالية بخط مستقيم؟"),T("Check DWG","مراجعة الكاد"),F.MessageBoxButtons.YesNo,F.MessageBoxIcon.Warning,F.MessageBoxDefaultButton.Button2)!=F.DialogResult.Yes)return;
 Rows=rows.ToArray();
 if(Settings.Export){
 if(!Settings.Only&&F.MessageBox.Show(T("Save DWG now? Cancelling the Revit changes later will keep the exported file.","حفظ الكاد الآن؟ يظل الملف محفوظًا حتى عند إلغاء تعديلات ريفيت."),GridVersion.Title,F.MessageBoxButtons.OKCancel)!=F.DialogResult.OK)return;
 using var save=new F.SaveFileDialog{Filter="DWG|*.dwg",FileName=Path.GetFileNameWithoutExtension(source)+"-Grids.dwg"};
 if(save.ShowDialog()!=F.DialogResult.OK)return;
 if(File.Exists(save.FileName)){F.MessageBox.Show(T("Choose a new filename.","اختر اسم ملف جديدًا."));return;}
 Settings.Output=save.FileName;
 try{Clean.Write(Rows,Center,Scale,unit.SelectedIndex,Settings);}catch(Exception ex){F.MessageBox.Show(ex.Message);return;}
 F.MessageBox.Show(T("DWG saved and verified","تم حفظ الكاد والتحقق منه")+"\n"+Settings.Output);
 }
 DialogResult=F.DialogResult.OK;
 }
#if EXPORTER
 [STAThread] public static void Main(){
 F.Application.EnableVisualStyles();
 try{
 using var open=new F.OpenFileDialog{Filter="DWG|*.dwg",Title=GridVersion.Title};
 if(open.ShowDialog()!=F.DialogResult.OK)return;
 using var p=new Preview(new Scan(Reader.Read(open.FileName),true),true,open.FileName);
 p.ShowDialog();
 }catch(Exception ex){F.MessageBox.Show(ex.Message,GridVersion.Title);}
 }
#else
 public static string[][] Pick(bool grid,out Choices settings){
 using var f=new FileOpenDialog(T("AutoCAD drawing (*.dwg)|*.dwg","لوحة أوتوكاد (*.dwg)|*.dwg"));f.Title=grid?T("Select grid drawing","اختر لوحة المحاور"):"Select section drawing";
 if(f.Show()!=ItemSelectionDialogResult.Confirmed)throw new OperationCanceledException();
 var path=ModelPathUtils.ConvertModelPathToUserVisiblePath(f.GetSelectedModelPath());
 var scan=new Scan(Reader.Read(path),grid);using var p=new Preview(scan,grid,path);
 if(p.ShowDialog()!=F.DialogResult.OK)throw new OperationCanceledException();settings=p.Settings;return p.Rows;
 }
#endif
}
}
