using System;
using System.IO;
internal static class AJLanguage {
 static readonly string FileName=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"AbduljalilGridsDWG","language.txt");
 public static bool Arabic=Load();
 static bool Load(){try{return File.Exists(FileName)&&File.ReadAllText(FileName).Trim()=="ar";}catch{return false;}}
 public static string T(string en,string ar){return Arabic?ar:en;}
 public static void Switch(){Arabic=!Arabic;try{Directory.CreateDirectory(Path.GetDirectoryName(FileName));File.WriteAllText(FileName,Arabic?"ar":"en");}catch(IOException){}catch(UnauthorizedAccessException){}}
}
