using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AbyssHunter.Save;
using AbyssHunter.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace AbyssHunter.EditorTools
{
    [InitializeOnLoad]
    public static class Release030Verification
    {
        private const string SuiteKey = "AbyssHunter.030Suite";
        private const string StepKey = SuiteKey + ".step";
        private const string StartKey = SuiteKey + ".start";
        private const string SuiteReport = "Logs/v030-suite.txt";
        private const string PresentationFlag = "Logs/run-presentation-verification.flag";
        private static readonly string[] Reports = { "heavy-combat", "expedition", "presentation", "atmosphere", "account-flow" };
        private static readonly string[] Flags = { "AbyssHunter.HeavyTest", "AbyssHunter.ExpeditionTest", null, "AbyssHunter.ArtReview", "AbyssHunter.AccountFlowTest" };

        static Release030Verification()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    SessionState.EraseBool("AbyssHunter.LocalVerification");
                    if (SessionState.GetBool(SuiteKey,false)) EditorApplication.delayCall += CompleteStep;
                }
            };
        }
        [MenuItem("Tools/深渊猎手/验证/运行 v0.3.0 回归 %&v")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            StartSuite(0);
        }
        [MenuItem("Tools/深渊猎手/验证/账号与第二关操作回归 %&k")]
        public static void AccountsOnly()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            StartSuite(Reports.Length - 1);
        }

        private static string ReportPath(string group) => "Logs/" + group + "-verification.txt";

        private static void StartSuite(int firstStep)
        {
            Directory.CreateDirectory("Logs");
            File.WriteAllText(SuiteReport, "RUNNING");
            if (firstStep == 0)
            {
                File.WriteAllText(ReportPath("profiles-030"), "RUNNING");
                Profiles();
            }
            typeof(PortfolioTools).GetMethod("SetGameResolution",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{1600,900});
            SessionState.SetBool(SuiteKey, true);
            SessionState.SetInt(StartKey, firstStep);
            SessionState.SetInt(StepKey, firstStep);
            Next();
        }

        private static bool HasCompletion(string[] lines)
        {
            string last = lines.LastOrDefault(line => !string.IsNullOrWhiteSpace(line)) ?? "";
            return lines.Any(line => line.StartsWith("PASS |", StringComparison.Ordinal) ||
                       line.StartsWith("FAIL |", StringComparison.Ordinal)) &&
                (last == "DONE" || last.StartsWith("DONE | ", StringComparison.Ordinal));
        }

        private static string[] ReadReport(string group) =>
            File.Exists(ReportPath(group)) ? File.ReadAllLines(ReportPath(group)) : Array.Empty<string>();

        private static void CompleteStep()
        {
            if (!SessionState.GetBool(SuiteKey, false)) return;
            int step = SessionState.GetInt(StepKey, 0);
            string group = Reports[step];
            if (Flags[step] != null) SessionState.EraseBool(Flags[step]);
            else File.Delete(PresentationFlag);

            if (!HasCompletion(ReadReport(group)))
            {
                Finish(new[] { $"FAIL | {group}: execution ended before the report completed." });
                return;
            }
            SessionState.SetInt(StepKey, step + 1);
            Next();
        }

        private static void Next()
        {
            int step = SessionState.GetInt(StepKey, 0);
            if (step == Reports.Length)
            {
                int start = SessionState.GetInt(StartKey, 0);
                var groups = Reports.Skip(start);
                if (start == 0) groups = groups.Prepend("profiles-030");
                var failures = new List<string>();
                foreach (string group in groups)
                {
                    string[] lines = ReadReport(group);
                    if (!HasCompletion(lines)) failures.Add($"FAIL | {group}: incomplete report.");
                    else if (lines.Any(line => line.StartsWith("FAIL |", StringComparison.Ordinal)))
                        failures.Add($"FAIL | {group}: one or more checks failed.");
                }
                Finish(failures);
                return;
            }

            bool accountFlow = step == Reports.Length - 1;
            bool presentation = Flags[step] == null;
            File.WriteAllText(ReportPath(Reports[step]), "RUNNING");
            File.WriteAllText(SuiteReport, $"RUNNING | {Reports[step]}");
            SessionState.SetBool("AbyssHunter.LocalVerification", !accountFlow);
            EditorSceneManager.OpenScene(accountFlow || presentation ? "Assets/Scenes/MainMenu.unity" : "Assets/Scenes/SampleScene.unity");
            if (presentation) File.WriteAllText(PresentationFlag, "1");
            else SessionState.SetBool(Flags[step], true);
            EditorApplication.isPlaying = true;
        }

        private static void Finish(IReadOnlyList<string> failures)
        {
            SessionState.EraseBool(SuiteKey);
            SessionState.EraseInt(StepKey);
            SessionState.EraseInt(StartKey);
            bool failed = failures.Count > 0;
            File.WriteAllLines(SuiteReport, failures.Append(failed ? "DONE | FAILED" : "DONE | PASSED"));
            if (Application.isBatchMode || Environment.GetCommandLineArgs().Contains("-030-exit"))
                EditorApplication.Exit(failed ? 1 : 0);
        }
        [MenuItem("Tools/深渊猎手/验证/验证营地与账号档案")]
        public static void Profiles()
        {
            string directory=Path.GetFullPath("Logs/profile-fixtures-"+Guid.NewGuid().ToString("N"));
            var lines=new List<string>();
            void Check(bool pass,string text)=>lines.Add((pass?"PASS | ":"FAIL | ")+text);
            var first=new AccountProgress(directory,"TITLE","PLAYER-A");var other=new AccountProgress(directory,"TITLE","PLAYER-B");
            Check(!first.Completed("sunken-ruins"),"New profile starts locked");
            Check(first.RecordCompletion("sunken-ruins",120),"Completion persists");
            Check(!other.Completed("sunken-ruins"),"Accounts are isolated");
            var reload=new AccountProgress(directory,"TITLE","PLAYER-A");
            Check(reload.Completed("sunken-ruins") && reload.BestSeconds("sunken-ruins")==120,"Restart restores completion and best time");
            reload.RecordCompletion("sunken-ruins",150);reload.RecordCompletion("sunken-ruins",100);
            Check(reload.BestSeconds("sunken-ruins")==100,"Only faster successful runs replace best time");
            string path=Directory.GetFiles(directory,"*.json").Single(); File.WriteAllText(path,"broken");
            var recovered=new AccountProgress(directory,"TITLE","PLAYER-A");
            Check(recovered.Completed("sunken-ruins") && Directory.GetFiles(directory,"*.damaged-*").Length==1,"Corruption preserves original and reads backup");
            string blocked=Path.Combine(directory,"file-not-directory");File.WriteAllText(blocked,"fixture");
            var unwritable=new AccountProgress(blocked,"TITLE","PLAYER-A");
            Check(!unwritable.RecordCompletion("sunken-ruins",1) && !unwritable.Completed("sunken-ruins"),"Failed write does not unlock or claim success");
            Check(!reload.RecordCompletion("sunken-ruins",float.NaN),"Invalid time is rejected");
            string legacy = Path.Combine(directory, "v1");
            Directory.CreateDirectory(legacy);
            string legacyFile = Path.Combine(legacy, Path.GetFileName(path));
            File.WriteAllText(legacyFile, "{\"version\":1,\"levels\":[{\"levelId\":\"sunken-ruins\",\"completed\":true,\"bestSeconds\":80}]}");
            var veteran = new AccountProgress(legacy,"TITLE","PLAYER-A");
            var secondWindow = new AccountProgress(legacy,"TITLE","PLAYER-A");
            Check(veteran.Completed("sunken-ruins") && veteran.BestSeconds("sunken-ruins")==80 &&
                veteran.BankedShards==0 && veteran.VitalityRank==0,"Version 1 retains progression and starts with zero training");
            Check(!veteran.TrainVitality(0) && veteran.BankedShards==0,"Insufficient funds cannot train");
            Check(veteran.RecordCompletion("abyss-depths",60,8) && secondWindow.RecordCompletion("sunken-ruins",90,4) &&
                secondWindow.BankedShards==12 && secondWindow.Completed("abyss-depths"),"Two windows retain both extraction rewards");
            Check(veteran.TrainVitality(0) && veteran.BankedShards==10 && !secondWindow.TrainVitality(0) &&
                secondWindow.BankedShards==10,"A stale offer cannot charge a higher price");
            using (File.Open(legacyFile+".lock",FileMode.Open,FileAccess.Write,FileShare.None))
                Check(!veteran.TrainVitality(1) && veteran.VitalityRank==1 && veteran.BankedShards==10,"Write conflict leaves training and balance intact");
            Check(veteran.TrainVitality(1) && veteran.BankedShards==6 && veteran.TrainVitality(2) &&
                veteran.BankedShards==0 && !veteran.TrainVitality(3),"Three ranks cost two, four and six; maximum rank blocks purchases");
            veteran = new AccountProgress(legacy,"TITLE","PLAYER-A");
            Check(veteran.VitalityRank==3 && veteran.BankedShards==0 && veteran.BestSeconds("sunken-ruins")==80 &&
                veteran.Completed("abyss-depths"),"Reopening migrated profile retains training, unlocks and best time");
            var newcomer = new AccountProgress(legacy,"TITLE","PLAYER-B");
            Check(newcomer.VitalityRank==0 && newcomer.BankedShards==0 && !newcomer.Completed("sunken-ruins"),"Training and funds are account-specific");
            string v2 = Path.Combine(directory, "v2");
            Directory.CreateDirectory(v2);
            File.WriteAllText(Path.Combine(v2, Path.GetFileName(path)),
                "{\"version\":2,\"bankedShards\":6,\"vitalityRank\":1,\"levels\":[{\"levelId\":\"sunken-ruins\",\"completed\":true,\"bestSeconds\":65}]}");
            var lantern = new AccountProgress(v2,"TITLE","PLAYER-A");
            var stale = new AccountProgress(v2,"TITLE","PLAYER-A");
            Check(lantern.RekindleRank==0 && lantern.VitalityRank==1 && lantern.BankedShards==6 &&
                lantern.BestSeconds("sunken-ruins")==65,"Version 2 retains treasury, vitality and times; rekindle starts locked");
            Check(lantern.TrainRekindle(0) && lantern.BankedShards==4 && !stale.TrainRekindle(0) &&
                stale.BankedShards==4 && stale.RekindleRank==1,"Unlock charges two once across stale offers");
            Check(stale.TrainRekindle(1) && stale.BankedShards==0 && !stale.TrainRekindle(2) &&
                !lantern.TrainVitality(1),"Mastery charges four and shares the treasury with vitality");
            var mastered = new AccountProgress(v2,"TITLE","PLAYER-A");
            Check(mastered.RekindleRank==2 && mastered.VitalityRank==1 && mastered.BestSeconds("sunken-ruins")==65 &&
                new AccountProgress(v2,"TITLE","PLAYER-B").RekindleRank==0,"Rekindle rank survives reopening and stays with the account");
            string future = "{\"version\":4,\"levels\":[]}";
            File.WriteAllText(legacyFile, future);
            Check(!veteran.RecordCompletion("sunken-ruins",50,2) && File.ReadAllText(legacyFile)==future,
                "An older client leaves a newer save untouched");
            File.WriteAllText(legacyFile, "damaged while the game was running");
            Check(veteran.RecordCompletion("sunken-ruins",75,2) && veteran.Completed("abyss-depths") &&
                Directory.GetFiles(legacy,"*.damaged-*").Any(file => File.ReadAllText(file)=="damaged while the game was running"),
                "Mid-session corruption preserves the damaged file and recovers the previous snapshot");
            lines.Add("DONE | Local fixtures only; no network authentication exercised.");File.WriteAllLines("Logs/profiles-030-verification.txt",lines);
        }
        [MenuItem("Tools/深渊猎手/构建/构建 v0.3.0 验证与发布包 %&b")]
        public static void BuildPlayers()
        {
            PortfolioTools.BuildInventoryVerification();
            File.Copy("Logs/portfolio-build.txt","Logs/v030-development-build.txt",true);
            PortfolioTools.BuildRelease();
            File.Copy("Logs/portfolio-build.txt","Logs/v030-release-build.txt",true);
        }
    }
}
