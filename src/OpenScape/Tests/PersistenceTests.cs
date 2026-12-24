using System;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace OpenScape;

internal static class PersistenceTests
{
    internal static void Run(Action<string,Action> test)
    {
        static void Assert(bool value){if(!value)throw new Exception("Assertion failed");}
        void Fixture(string name,Action<string> run)=>test(name,()=>
        {
            string root=Path.Combine(Path.GetTempPath(),"OpenScape-persistence-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
            try{run(root);}finally{foreach(string file in Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories))File.SetAttributes(file,FileAttributes.Normal);Directory.Delete(root,true);}
        });
        Fixture("Migration fresh copy rebases only internal clipboard images and retains legacy",root=>
        {
            string legacy=Path.Combine(root,"LumaIsland"),next=Path.Combine(root,"OpenScape");var old=new Store(legacy);
            string images=Path.Combine(legacy,"clipboard-images");Directory.CreateDirectory(images);string image=Path.Combine(images,"test.png");File.WriteAllBytes(image,new byte[]{1,2,3});
            old.Save("settings",new Settings{Width=311,AutoStart=true,ClipboardHistory=true,Shortcuts=new(){new(){Name="External",Target=image}}});
            old.Save("productivity",new ProductivityData{Note="private",Tasks=new(){new(){Text="keep"}},Shelf=new(){new(){Path=image}},Clips=new(){new(){Kind="image",ImagePath=image},new(){Kind="image",ImagePath=Path.Combine(root,"outside.png")}}});
            old.Save("activities",new {Activities=new[]{new {Name="Keep",Steps=new[]{new {Target=new {Name="Keep",Target=image}}}}}});
            var migrated=Store.Migrate(legacy,next);var data=migrated.Load<ProductivityData>("productivity");var settings=migrated.Load<Settings>("settings");
            Assert(migrated.DirectoryPath==next && Directory.Exists(legacy) && File.Exists(image) && settings.Width==311 && settings.AutoStart && settings.ClipboardHistory);
            Assert(data.Clips[0].ImagePath==Path.Combine(next,"clipboard-images","test.png") && data.Clips[1].ImagePath==Path.Combine(root,"outside.png") && data.Shelf[0].Path==image && settings.Shortcuts[0].Target==image && data.Note=="private" && data.Tasks.Count==1);
            Assert(File.ReadAllText(Path.Combine(next,"activities.json"))==File.ReadAllText(Path.Combine(legacy,"activities.json")));
        });
        Fixture("Migration ignores interrupted staging and never merges existing destination",root=>
        {
            string legacy=Path.Combine(root,"legacy"),next=Path.Combine(root,"next");new Store(legacy).Save("settings",new Settings{Width=301});Directory.CreateDirectory(next+".migration-interrupted");File.WriteAllText(Path.Combine(next+".migration-interrupted","settings.json"),"{broken");
            var migrated=Store.Migrate(legacy,next);Assert(migrated.Load<Settings>("settings").Width==301);
            new Store(next).Save("settings",new Settings{Width=322});var existing=Store.Migrate(legacy,next);Assert(existing.Load<Settings>("settings").Width==322 && existing.Warning!.Contains("Both"));
        });
        Fixture("Migration invalid JSON or blocked destination falls back with warning",root=>
        {
            string legacy=Path.Combine(root,"legacy"),next=Path.Combine(root,"next");var old=new Store(legacy);old.Save("settings",new Settings{Width=301});File.WriteAllText(Path.Combine(legacy,"broken.json"),"{broken");
            var failed=Store.Migrate(legacy,next);Assert(failed.DirectoryPath==legacy && failed.Warning!=null && !Directory.Exists(next) && failed.Load<Settings>("settings").Width==301);
            File.Delete(Path.Combine(legacy,"broken.json"));File.WriteAllText(Path.Combine(legacy,"productivity.json"),"{\"Tasks\":\"invalid\"}");failed=Store.Migrate(legacy,next);Assert(failed.DirectoryPath==legacy && failed.Warning!=null && !Directory.Exists(next));File.Delete(Path.Combine(legacy,"productivity.json"));File.SetAttributes(Path.Combine(legacy,"settings.json"),FileAttributes.ReadOnly);failed=Store.Migrate(legacy,next);Assert(failed.DirectoryPath==legacy && failed.Warning!=null && !Directory.Exists(next));File.SetAttributes(Path.Combine(legacy,"settings.json"),FileAttributes.Normal);File.WriteAllText(next,"blocked");File.SetAttributes(next,FileAttributes.ReadOnly);
            failed=Store.Migrate(legacy,next);Assert(failed.DirectoryPath==legacy && failed.Warning!=null && failed.Load<Settings>("settings").Width==301);
        });
        Fixture("Explicit Store path does not migrate sibling legacy data",root=>
        {string legacy=Path.Combine(root,"LumaIsland"),next=Path.Combine(root,"OpenScape");new Store(legacy).Save("settings",new Settings{Width=301});var isolated=new Store(next);Assert(isolated.Load<Settings>("settings").Width==400 && !File.Exists(Path.Combine(next,"settings.json")));});
        Fixture("Reset category all and restore preserve capture startup shortcuts and personal files",root=>
        {
            var store=new Store(root);var settings=new Settings{Width=333,Accent="#112233",SettingsMaterial="Native Mica",AutoStart=true,ClipboardHistory=true,Shortcuts=new(){new(){Name="Keep",Target="external"}}};
            store.Save("productivity",new ProductivityData{Note="keep",Tasks=new(){new(){Text="keep"}},Clips=new(){new(){Text="keep"}}});string before=File.ReadAllText(Path.Combine(root,"productivity.json"));
            PreferenceReset.Reset(store,settings,"Appearance");Assert(settings.Width==333 && settings.Accent=="#FFFFFF" && SettingsBackdrop.Requested(settings)=="Solid" && settings.AutoStart && settings.ClipboardHistory && settings.Shortcuts[0].Target=="external");
            PreferenceReset.Restore(store,settings);Assert(settings.Accent=="#112233" && settings.Width==333 && settings.SettingsMaterial=="Native Mica");
            PreferenceReset.Reset(store,settings,null);Assert(settings.Width==400 && settings.Accent=="#FFFFFF" && settings.AutoStart && settings.ClipboardHistory && settings.Shortcuts[0].Target=="external" && before==File.ReadAllText(Path.Combine(root,"productivity.json")));
            settings.ClipboardHistory=false;settings.AutoStart=false;PreferenceReset.Restore(store,settings);Assert(settings.Width==333 && !settings.ClipboardHistory && !settings.AutoStart);
        });
        Fixture("Restore previous profiles without opting in to history deletion or fullscreen blocking",root=>
        {
            var store=new Store(root);
            var old=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(new Settings{Width=325}))!.AsObject();
            foreach(string name in new[]{"LyricsFolder","LyricsLocalOnly","LyricsAllLanguages","FullscreenQuietMode","ClipRetentionHours","ClearClipsOnRestart","NewsConnected","NewsApiBaseUrl"})old.Remove(name);
            File.WriteAllText(Path.Combine(root,"preference-backup.json"),old.ToJsonString());
            var settings=new Settings();PreferenceReset.Restore(store,settings);
            Assert(settings.Width==325 && !settings.FullscreenQuietMode && !settings.LyricsAllLanguages && settings.LyricsFolder=="" && !settings.LyricsLocalOnly &&
                settings.ClipRetentionHours==0 && !settings.ClearClipsOnRestart && !settings.NewsConnected && settings.NewsApiBaseUrl==NewsService.DefaultApi);
            settings.FullscreenQuietMode=true;settings.ClearClipsOnRestart=true;settings.LyricsFolder="private-folder";settings.LyricsLocalOnly=true;
            Assert(!CustomizationProfile.Export(settings).Contains("private-folder"));
            var imported=new Settings();CustomizationProfile.Import(CustomizationProfile.Export(settings),imported);
            Assert(imported.FullscreenQuietMode && !imported.ClearClipsOnRestart && imported.LyricsFolder=="" && !imported.LyricsLocalOnly);
        });
        Fixture("Pre-material preference backups restore the original solid Settings surface",root=>
        {
            var store=new Store(root);var old=System.Text.Json.Nodes.JsonNode.Parse(JsonSerializer.Serialize(new Settings{Width=333}))!;
            old.AsObject().Remove("SettingsMaterial");File.WriteAllText(Path.Combine(root,"preference-backup.json"),old.ToJsonString());
            var settings=new Settings{SettingsMaterial="Native Acrylic"};PreferenceReset.Restore(store,settings);
            Assert(settings.Width==333 && SettingsBackdrop.Requested(settings)=="Solid");
        });
        Fixture("Backup save errors abort reset and invalid restore leaves settings intact",root=>
        {
            var store=new Store(root);var settings=new Settings{Width=333};store.Save("settings",settings);string before=File.ReadAllText(Path.Combine(root,"settings.json"));Directory.CreateDirectory(Path.Combine(root,"preference-backup.json"));
            bool failed=false;try{PreferenceReset.Reset(store,settings,null);}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){failed=true;}Assert(failed && settings.Width==333 && before==File.ReadAllText(Path.Combine(root,"settings.json")));
            Directory.Delete(Path.Combine(root,"preference-backup.json"));File.WriteAllText(Path.Combine(root,"preference-backup.json"),"{\"Width\":299}");failed=false;try{PreferenceReset.Restore(store,settings);}catch(InvalidDataException){failed=true;}Assert(failed && settings.Width==333 && before==File.ReadAllText(Path.Combine(root,"settings.json")));
        });
        test("Reset category map covers all resettable preferences exactly once",()=>
        {var excluded=new[]{"AutoStart","ClipboardHistory","Shortcuts"};var keys=PreferenceReset.Categories.Values.SelectMany(v=>v).ToArray();Assert(keys.Distinct().Count()==keys.Length && typeof(Settings).GetProperties().Where(p=>p.CanWrite && !excluded.Contains(p.Name)).All(p=>keys.Contains(p.Name)));});
        test("Tuck defaults bounds profile and all shortcut conflicts",()=>
        {
            var s=new Settings();Assert(!s.AlwaysTucked && s.TuckEdge==6 && s.HideFullscreen && !s.HideMaximized && s.TuckHotkeyKey=="T");
            s.TuckEdge=1;s.Normalize();Assert(s.TuckEdge==1 && AutoTuckPolicy.Offset(32,s.TuckEdge)==-31);s.TuckEdge=99;s.Normalize();Assert(s.TuckEdge==12 && AutoTuckPolicy.Offset(32,s.TuckEdge)==-20);
            s.AlwaysTucked=true;var other=new Settings();CustomizationProfile.Import(CustomizationProfile.Export(s),other);Assert(other.AlwaysTucked && other.TuckEdge==12);
            s.TuckHotkeyKey="I";Assert(HotkeyPolicy.Conflict(s,"Tuck").Contains("Panel") && HotkeyPolicy.Conflict(s,"Panel").Contains("Tuck"));s.HotkeyEnabled=false;s.TuckHotkeyKey="H";Assert(HotkeyPolicy.Conflict(s,"Tuck").Contains("Visibility"));s.TuckHotkeyEnabled=false;Assert(HotkeyPolicy.Conflict(s,"Visibility")=="");s.HotkeyEnabled=true;s.HotkeyKey="H";Assert(HotkeyPolicy.Conflict(s,"Visibility").Contains("Panel"));
        });
    }
}
