using System;
using System.IO;
using System.Xml.Serialization;

// All application state lives next to the executable. No installer, registry or AppData dependency.
public static class PortableStorage {
 public static string Root {get{return AppDomain.CurrentDomain.BaseDirectory;}}
 public static string Settings {get{return Ensure("Settings");}}
 public static string Profiles {get{return Ensure(Path.Combine("Configurations","Profiles"));}}
 public static string Cabinets {get{return Ensure(Path.Combine("Configurations","Cabinets"));}}
 public static string Effects {get{return Ensure("Effects");}}
 public static string Artwork {get{return Ensure(Path.Combine("Assets","Cabinets"));}}
 public static string ProfilePath {get{return Path.Combine(Profiles,"profile.xml");}}
 public static string WizardPath {get{return Path.Combine(Settings,"wizard-settings.xml");}}
 static string Ensure(string relative){
  var full=Path.Combine(Root,relative);
  Directory.CreateDirectory(full);
  return full;
 }
 public static void Initialize(){
  var ignored=new[]{Settings,Profiles,Cabinets,Effects,Artwork};
  // Legacy portable installs stored their profile in the application root.
  string legacy=Path.Combine(Root,"profile.xml");
  if(!File.Exists(ProfilePath)&&File.Exists(legacy))File.Copy(legacy,ProfilePath);
 }
 public static void SaveXml<T>(string path,T value){
  Directory.CreateDirectory(Path.GetDirectoryName(path));
  var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try{
   using(var stream=File.Create(temp))
    new XmlSerializer(typeof(T)).Serialize(stream,value);
   if(File.Exists(path))File.Replace(temp,path,null);
   else File.Move(temp,path);
  }finally{if(File.Exists(temp))File.Delete(temp);}
 }
}
[Serializable]
public class CabinetWizardPreferences {
 public bool ShowAtStartup {get;set;}
 public CabinetWizardPreferences(){ShowAtStartup=true;}
 public static CabinetWizardPreferences Read(){
  var path=PortableStorage.WizardPath;
  if(!File.Exists(path))return new CabinetWizardPreferences();
  try{
   using(var stream=File.OpenRead(path))
    return (CabinetWizardPreferences)new XmlSerializer(typeof(CabinetWizardPreferences)).Deserialize(stream);
  }catch{return new CabinetWizardPreferences();}
 }
 public void Save(){PortableStorage.SaveXml(PortableStorage.WizardPath,this);}
}
