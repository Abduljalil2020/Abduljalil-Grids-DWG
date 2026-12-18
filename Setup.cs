using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using System.Security;
using System.Linq;
using System.Collections.Generic;
class Setup:Form{
 const string id="AbduljalilGridsDWG", title="Abduljalil-Grids-DWG", guid="b0ca5ff8-d8ec-49a7-aea9-47bbccd17f15";
 CheckedListBox list=new CheckedListBox();
 string root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"Autodesk","Revit","Addins");
 static byte[] Read(string n){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(n)){if(stream==null)throw new Exception(n);using(var ms=new MemoryStream()){stream.CopyTo(ms);return ms.ToArray();}}}
 static void Install(string dir,int y){
 var dest=Path.Combine(dir,id);var manifest=dest+".addin";
 if(File.Exists(manifest)||File.Exists(Path.Combine(dest,id+".dll"))||File.Exists(Path.Combine(dest,"About.html"))||(Directory.Exists(dest)&&(File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0))throw new IOException(T("Already installed or folder exists. No changes made.","الأداة مثبتة أو مجلدها موجود. لم يتم التغيير."));
 var dll=Path.Combine(dest,id+".dll");
 var xml="<RevitAddIns><AddIn Type=\"Command\"><Assembly>"+SecurityElement.Escape(dll)+"</Assembly><AddInId>"+guid+"</AddInId><FullClassName>DirectCad.Grids</FullClassName><Text>"+title+"</Text><VendorId>AJIL</VendorId><VendorDescription>Abduljalil BIM</VendorDescription></AddIn></RevitAddIns>";
 var data=Read(y.ToString());var about=Read("About");
 Directory.CreateDirectory(dest);
 try{File.WriteAllBytes(dll,data);File.WriteAllBytes(Path.Combine(dest,"About.html"),about);
 using(var writer=new StreamWriter(new FileStream(manifest,FileMode.CreateNew,FileAccess.Write)))writer.Write(xml);}
 catch{throw new IOException(T("Installation incomplete. Check permissions and folder: ","لم يكتمل التثبيت. راجع الصلاحيات والمجلد ")+dest);}
 }

 static string T(string a,string b){return AJLanguage.T(a,b);}
 static void RemoveTool(string dir){
 var dest=Path.Combine(dir,id);var manifest=dest+".addin";
 if(!File.Exists(manifest))throw new IOException(T("Not installed.","الأداة غير مثبتة."));
 var doc=new System.Xml.XmlDocument();doc.XmlResolver=null;doc.Load(manifest);
 var dll=Path.Combine(dest,id+".dll");
 if(doc.SelectNodes("//AddIn").Count!=1||doc.SelectSingleNode("//AddInId").InnerText!=guid||!String.Equals(doc.SelectSingleNode("//Assembly").InnerText,dll,StringComparison.OrdinalIgnoreCase)||(Directory.Exists(dest)&&(File.GetAttributes(dest)&FileAttributes.ReparsePoint)!=0))throw new IOException(T("Unexpected installation. Nothing removed.","ملفات التثبيت غير مطابقة. لم يتم الحذف."));
 if(Directory.Exists(dest)){
 File.Delete(dll);File.Delete(Path.Combine(dest,"About.html"));
 if(!Directory.EnumerateFileSystemEntries(dest).Any())Directory.Delete(dest);}
 File.Delete(manifest);
 }
 Label head=new Label(),note=new Label();
 Button lang=new Button(),install=new Button(),uninstall=new Button();
 bool[] detected=new bool[7];
 Setup(){
 ClientSize=new System.Drawing.Size(520,445);StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;
 Controls.AddRange(new Control[]{head,lang,list,install,uninstall,note});
 head.SetBounds(20,19,330,48);lang.SetBounds(365,15,135,36);
 list.SetBounds(20,75,480,185);list.CheckOnClick=true;
 note.SetBounds(20,275,480,66);install.SetBounds(275,365,225,48);uninstall.SetBounds(20,365,225,48);
 for(int y=2021;y<=2027;y++){
 bool found=File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Autodesk","Revit "+y,"Revit.exe"))||Microsoft.Win32.Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Autodesk\Revit\"+y,"InstallationLocation",null)!=null;
 detected[y-2021]=found;list.Items.Add("Revit "+y,found);}
 lang.Click+=delegate{AJLanguage.Switch();RefreshText();};
 install.Click+=delegate{Run(false);};uninstall.Click+=delegate{Run(true);};RefreshText();
 }
 void RefreshText(){
 Text=title+T(" | Setup"," | التثبيت");lang.Text=T("العربية","English");
 if(list.RightToLeft!=(AJLanguage.Arabic?RightToLeft.Yes:RightToLeft.No)){
 foreach(Control c in Controls)c.Left=ClientSize.Width-c.Right;
 }
 list.RightToLeft=head.RightToLeft=note.RightToLeft=AJLanguage.Arabic?RightToLeft.Yes:RightToLeft.No;
 head.Text=T("Close Revit and select the target versions.","أغلق ريفيت وحدد الإصدارات المطلوبة.");
 note.Text=T("Requires AutoCAD Core Console. Unsigned installer.\nUninstall affects only this tool for the selected years. Your projects and other add-ins are preserved.","يتطلب AutoCAD Core Console. ملف التثبيت غير موقع رقميًا.\nالإزالة تخص أداة المحاور للسنوات المحددة فقط. لن تتغير مشاريعك أو الإضافات الأخرى.");
 install.Text=T("Install selected","تثبيت المحدد");uninstall.Text=T("Uninstall selected","إزالة تثبيت المحدد");
 for(int i=0;i<7;i++){var y=(2021+i).ToString();bool check=list.GetItemChecked(i);list.Items[i]="Revit "+y+(File.Exists(Path.Combine(root,y,id+".addin"))?T("   (installed)","   (مثبت)"):detected[i]?T("   (detected)","   (تم العثور عليه)"):"");list.SetItemChecked(i,check);}
 }
 void Run(bool remove){
 var years=list.CheckedIndices.Cast<int>().Select(i=>(2021+i).ToString()).ToArray();
 if(years.Length==0){MessageBox.Show(T("Select a version.","اختر إصدارًا."));return;}
 if(System.Diagnostics.Process.GetProcessesByName("Revit").Length>0){MessageBox.Show(T("Close Revit first.","أغلق ريفيت أولًا."));return;}
 if(remove&&MessageBox.Show(T("Remove this grid add-in for Revit ","هل تريد إزالة أداة المحاور لإصدارات ريفيت ")+string.Join(", ",years)+"?",title,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 var lines=new List<string>();foreach(var y in years){try{var dir=Path.Combine(root,y);if(remove)RemoveTool(dir);else Install(dir,int.Parse(y));lines.Add(y+T(remove?" removed":" installed",remove?" تمت الإزالة":" تم التثبيت"));}catch(Exception e){lines.Add(y+" "+e.Message);}}
 RefreshText();MessageBox.Show(string.Join("\n",lines.ToArray()),title);
 }
 [STAThread]static int Main(string[] args){
 if(args.Length==1&&args[0]=="--self-test"){var folder=Path.Combine(Path.GetTempPath(),"AJ-test-"+Guid.NewGuid().ToString("N"));try{for(int y=2021;y<=2027;y++){var path=Path.Combine(folder,y.ToString());Install(path,y);var doc=new System.Xml.XmlDocument();doc.Load(Path.Combine(path,id+".addin"));var file=doc.SelectSingleNode("//Assembly").InnerText;if(!File.ReadAllBytes(file).SequenceEqual(Read(y.ToString()))||!File.Exists(Path.Combine(path,id,"About.html")))return 2;
 try{Install(path,y);return 3;}catch(IOException){}
 var other=Path.Combine(path,id,"other.txt");File.WriteAllText(other,"test");RemoveTool(path);if(File.Exists(file)||File.Exists(Path.Combine(path,id+".addin"))||!File.Exists(other))return 4;Install(path,y);File.Delete(other);RemoveTool(path);if(Directory.Exists(Path.Combine(path,id)))return 5;
 }return 0;}finally{if(Directory.Exists(folder))Directory.Delete(folder,true);}}
 Application.EnableVisualStyles();Application.Run(new Setup());return 0;
 }
}
