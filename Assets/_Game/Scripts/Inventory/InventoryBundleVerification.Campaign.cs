#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using AbyssHunter.Combat;
using AbyssHunter.Save;
using AbyssHunter.UI;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AbyssHunter.Inventory
{
    public sealed partial class InventoryBundleVerification
    {
        private const string CampaignRealm = "LOCAL-CAMPAIGN";
        private const string CampaignHunter = "Hunter";
        private static readonly bool campaignRequested = Environment.GetCommandLineArgs().Contains("--campaign-review");
        private AccountProgress campaignProgress;
        private string campaignDirectory;
        internal static bool CampaignRequested => campaignRequested && !Application.isEditor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void BootCampaign()
        {
            if (!CampaignRequested || ReportOption() is not string path) return;
            var driver = CreateDriver(path);
            driver.campaignDirectory = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)), "campaign-" + Guid.NewGuid().ToString("N"));
            driver.campaignProgress = new AccountProgress(driver.campaignDirectory, CampaignRealm, CampaignHunter);
            var auth = PlayFabAuthentication.Instance;
            // An isolated realm also keeps account actions away from the real Windows login ticket.
            typeof(PlayFabAuthentication).GetProperty(nameof(PlayFabAuthentication.TitleId)).SetValue(auth, CampaignRealm);
            typeof(PlayFabAuthentication).GetProperty(nameof(PlayFabAuthentication.PlayerId)).SetValue(auth, CampaignHunter);
            typeof(PlayFabAuthentication).GetProperty(nameof(PlayFabAuthentication.Progress)).SetValue(auth, driver.campaignProgress);
        }

        private static Button CampaignButton(string name) =>
            GamePresentation.Current.GetComponentsInChildren<Button>().Single(b => b.name == name);

        private static void ClickCampaignButton(string name)
        {
            var button = CampaignButton(name);
            if (!button.interactable) throw new InvalidOperationException("当前流程无法操作 " + name);
            button.onClick.Invoke();
        }

        private IEnumerator RunCampaign()
        {
            yield return Until(() => GamePresentation.Current != null && GamePresentation.Current.State == GamePresentation.ScreenState.Menu, "等待新档主菜单");
            var auth = PlayFabAuthentication.Instance;
            Check(auth.TitleId == CampaignRealm && !auth.CanResume, "连续回归使用独立档案和账号域");
            ClickCampaignButton("BeginRun");
            Check(GamePresentation.Current.State == GamePresentation.ScreenState.LevelSelect &&
                LevelCatalog.All.Select((level, index) => CampaignButton("Level " + level.Id).interactable == (index == 0)).All(matches => matches),
                "新档选关只开放沉没遗迹");
            yield return new WaitForEndOfFrame();
            WriteFrame(Path.GetDirectoryName(Path.GetFullPath(reportPath)), "campaign-locked");
            ClickCampaignButton("Level " + LevelCatalog.All[0].Id);

            for (int i = 0; i < LevelCatalog.All.Length; i++)
            {
                var level = LevelCatalog.All[i];
                Check(GamePresentation.Current.State == GamePresentation.ScreenState.WeaponSelect &&
                    GamePresentation.Current.GetComponentsInChildren<Text>().Any(t => t.text.Contains(level.Title)), "出战选择对应 " + level.Title);
                ClickCampaignButton("Equip Sword");
                yield return Until(() => SceneManager.GetActiveScene().name == level.Scene &&
                    GamePresentation.Current != null && GamePresentation.Current.State == GamePresentation.ScreenState.Playing, "等待 " + level.Title);
                yield return VerifyExpedition(level, HunterWeapon.Sword);

                var saved = new AccountProgress(campaignDirectory, CampaignRealm, CampaignHunter);
                Check(saved.BestSeconds(level.Id) > 0 && saved.BankedShards == campaignProgress.BankedShards &&
                    LevelCatalog.All.Select((stage, index) => saved.Completed(stage.Id) == (index <= i)).All(matches => matches),
                    "重读档案确认通关顺序、用时和余额：" + level.Title);
                if (i + 1 < LevelCatalog.All.Length)
                    ClickCampaignButton("NextLevel");
            }

            ClickCampaignButton("Menu");
            yield return Until(() => SceneManager.GetActiveScene().name == SceneFlow.MainMenuScene &&
                GamePresentation.Current != null && GamePresentation.Current.State == GamePresentation.ScreenState.LevelSelect, "等待结局返回选关");
            Check(LevelCatalog.All.All(level => CampaignButton("Level " + level.Id).interactable), "结局返回后五关均可重玩");
            var other = new AccountProgress(campaignDirectory, CampaignRealm, "OtherHunter");
            Check(other.BankedShards == 0 && LevelCatalog.All.All(level => !other.Completed(level.Id)), "同目录另一隔离猎手未获得通关与碎片");
        }
    }
}
#endif
