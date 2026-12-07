#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using AbyssHunter.Character;
using AbyssHunter.Combat;
using AbyssHunter.UI;
using AbyssHunter.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace AbyssHunter.Enemy
{
    // Editor-only integration fixtures. Not part of normal gameplay or demo input replay.
    public sealed class HeavyCombatVerification : MonoBehaviour
    {
        private readonly List<string> report=new();
        private Keyboard keyboard;private Mouse mouse;
        private PlayerMovement player;private Health playerHealth;private PooledEnemy brute;
        private EnemyPool pool;private int errors;
        private static string Output => Path.GetFullPath("Logs/heavy-combat-verification.txt");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if(!SessionState.GetBool("AbyssHunter.HeavyTest",false))return;
            SessionState.EraseBool("AbyssHunter.HeavyTest");
            var obj=new GameObject("Heavy combat integration verification").AddComponent<HeavyCombatVerification>();
            DontDestroyOnLoad(obj);
        }
        private void Awake()
        {
            keyboard=InputSystem.AddDevice<Keyboard>();mouse=InputSystem.AddDevice<Mouse>();
            Application.runInBackground=true;Application.logMessageReceived+=OnLog;
        }
        private void OnLog(string message,string stack,LogType type)
        {if(type==LogType.Error||type==LogType.Exception){errors++;Check(false,message+"\n"+stack);}}
        private void Check(bool pass,string message){report.Add((pass?"PASS | ":"FAIL | ")+message);File.WriteAllLines(Output,report);}
        private IEnumerator Start()
        {
            var stack=new Stack<IEnumerator>();stack.Push(Run());
            while(stack.Count>0)
            {
                var top=stack.Peek();bool moved;object current=null;
                try{moved=top.MoveNext();if(moved)current=top.Current;}
                catch(Exception e){Check(false,e.ToString());break;}
                if(!moved){stack.Pop();continue;}
                if(current is IEnumerator nested)stack.Push(nested);else yield return current;
            }
            Check(errors==0,"No runtime errors or exceptions.");
            report.Add("DONE | Heavy combat integration verification completed.");File.WriteAllLines(Output,report);
            InputSystem.RemoveDevice(keyboard);InputSystem.RemoveDevice(mouse);
            EditorApplication.isPlaying=false;
        }
        private IEnumerator Press(Key key,float hold=.04f)
        {
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));yield return new WaitForSecondsRealtime(hold);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());yield return null;
        }
        private IEnumerator WaitState(EnemyState state,float timeout=4)
        {
            float end=Time.realtimeSinceStartup+timeout;
            while(brute.Controller.CurrentState!=state && Time.realtimeSinceStartup<end)yield return null;
            Check(brute.Controller.CurrentState==state,"Reached heavy phase: "+state);
        }
        private void PlacePlayer(Vector3 p)
        {
            var cc=player.GetComponent<CharacterController>();cc.enabled=false;player.transform.position=p;cc.enabled=true;
        }
        private void ResetDuel()
        {
            brute.gameObject.SetActive(false);
            brute.transform.SetPositionAndRotation(new Vector3(-4,1,0),Quaternion.identity);
            brute.gameObject.SetActive(true);
            brute.GetComponent<NavMeshAgent>().Warp(new Vector3(-4,1,0));
            playerHealth.RestoreFullHealth();PlacePlayer(new Vector3(-4,1,2));
            brute.Controller.SetTarget(player.transform,true);
        }
        private IEnumerator Run()
        {
            Directory.CreateDirectory("Logs/heavy-combat");
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="SampleScene") {SceneFlow.LoadGame();yield return null;}
            var spawner=FindFirstObjectByType<EnemyWaveSpawner>();spawner.StopAllCoroutines();
            player=FindFirstObjectByType<PlayerMovement>();playerHealth=player.GetComponent<Health>();
            pool=FindObjectsByType<EnemyPool>(FindObjectsSortMode.None).First(p=>p.name=="HeavyEnemyPool");
            yield return pool.WaitUntilReady();
            while(GamePresentation.BlocksGameplay)yield return null;
            Check(pool.IsReady&&!pool.HasFailed,"Heavy Addressable prefab loads and prewarms.");
            brute=pool.Get(new Vector3(-4,1,0),Quaternion.identity);ResetDuel();
            var c=brute.Controller;var hp=brute.GetComponent<Health>();
            Check(c.IsHeavy && hp.MaximumHealth==150,"Heavy archetype has profile and 150 HP.");
            Check(c.IsInsideHeavySector(brute.transform.position+Vector3.forward*2) &&
                !c.IsInsideHeavySector(brute.transform.position+Vector3.back*2) &&
                !c.IsInsideHeavySector(brute.transform.position+Vector3.forward*3.2f),"Sector includes front, excludes rear and out-of-range points.");
            yield return WaitState(EnemyState.Windup);
            hp.TakeDamage(25);
            Check(hp.CurrentHealth==125 && !c.TryApplyKnockback(Vector3.back,1.2f,.15f),"Windup takes damage but resists knockback and interruption.");
            c.ApplyAttackDamage();Check(playerHealth.CurrentHealth==100,"Legacy animation event cannot damage during heavy windup.");
            while(c.PhaseElapsed<.4f)yield return null;
            GamePresentation.Current.ShowPause();float elapsed=c.PhaseElapsed;
            yield return new WaitForSecondsRealtime(.3f);
            Check(Mathf.Approximately(c.PhaseElapsed,elapsed)&&playerHealth.CurrentHealth==100,"Pause freezes telegraph and attack phase.");
            var sector = brute.transform.Find("Heavy attack sector").GetComponent<MeshRenderer>();
            var block = new MaterialPropertyBlock();
            sector.GetPropertyBlock(block);
            float expectedRadius = c.HeavyAttack.range * elapsed / c.HeavyAttack.windup;
            Check(sector.enabled && Mathf.Abs(block.GetFloat("_ChargeRadius") - expectedRadius) < .01f,
                "Paused ground arc matches the frozen windup clock.");
            ScreenCapture.CaptureScreenshot("Logs/heavy-combat/01-paused-windup.png");
            GamePresentation.Current.Resume();
            yield return null;ScreenCapture.CaptureScreenshot("Logs/heavy-combat/02-locked.png");
            var phaseLabel=brute.GetComponentInChildren<TextMesh>();
            Check(phaseLabel.font==GameFont.Chinese && phaseLabel.text=="方向已锁定" &&
                phaseLabel.text.All(ch=>phaseLabel.font.HasCharacter(ch)),"Heavy lock-on cue renders with the bundled Chinese font.");
            while (c.CurrentState == EnemyState.Windup && c.PhaseElapsed < .63f) yield return null;
            yield return new WaitForEndOfFrame();
            Check(c.CurrentState == EnemyState.Windup && phaseLabel.text == "即将落锤" && playerHealth.CurrentHealth == 100,
                "Crowded-fight cue appears before damage in the final locked windup.");
            yield return WaitState(EnemyState.Recovery);
            yield return null;
            Check(!sector.enabled, "Recovery removes both the timing arc and danger outline.");
            Check(phaseLabel.text=="破绽 · 趁机反击" && phaseLabel.text.All(ch=>phaseLabel.font.HasCharacter(ch)),
                "Heavy punish cue renders in Chinese without missing characters.");
            Check(playerHealth.CurrentHealth==75,"Standing in the committed sector takes exactly 25 damage.");
            c.ApplyAttackDamage();c.ApplyAttackDamage();
            Check(playerHealth.CurrentHealth==75,"Repeated clip events do not duplicate the heavy hit.");
            Check(c.TryApplyKnockback(Vector3.back,1.2f,.15f),"Recovery accepts a punish knockback.");
            Check(!c.TryApplyKnockback(Vector3.back,1.2f,.15f)&&Mathf.Approximately(c.RecoveryDuration,1.35f),"Recovery extends once to 1.35 seconds; repeated hits cannot stunlock.");
            ScreenCapture.CaptureScreenshot("Logs/heavy-combat/03-recovery.png");
            PlacePlayer(new Vector3(-4,1,8));yield return new WaitForSeconds(1.6f);
            Check(c.CurrentState==EnemyState.Chase,"Recovery finishes and resumes pursuit.");

            ResetDuel();yield return WaitState(EnemyState.Windup);
            while(c.PhaseElapsed<.4f)yield return null;
            Quaternion facing=c.transform.rotation;
            PlacePlayer(c.transform.position+Vector3.right*2);
            yield return new WaitForSeconds(.2f);
            Check(Quaternion.Angle(facing,c.transform.rotation)<.5f,"Final windup locks direction instead of tracking a sidestep.");
            yield return WaitState(EnemyState.Recovery);
            Check(playerHealth.CurrentHealth==100,"Sidestepping the locked sector avoids damage and still earns recovery.");

            // Zero displacement isolates the invulnerability window from spatial avoidance.
            var speed=typeof(PlayerMovement).GetField("dodgeSpeed",BindingFlags.Instance|BindingFlags.NonPublic);
            float original=(float)speed.GetValue(player);speed.SetValue(player,0f);
            ResetDuel();yield return WaitState(EnemyState.Windup);
            while(c.PhaseElapsed<.1f)yield return null;
            yield return Press(Key.Space);Check(playerHealth.IsInvulnerable,"Actual Space input grants dodge invulnerability.");
            yield return WaitState(EnemyState.Recovery);
            Check(playerHealth.CurrentHealth==75,"An early dodge ending inside the impact area takes damage.");
            yield return new WaitForSeconds(.3f);
            ResetDuel();yield return WaitState(EnemyState.Windup);
            while(c.PhaseElapsed<.68f)yield return null;
            yield return Press(Key.Space);yield return WaitState(EnemyState.Recovery);
            Check(playerHealth.CurrentHealth==100,"A timed dodge covering impact avoids damage while remaining in range.");
            speed.SetValue(player,original);

            yield return VerifyFlameWard();
            ResetDuel();yield return WaitState(EnemyState.Windup);
            var blocker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blocker.name = "Verification obstacle";
            blocker.transform.position = new Vector3(-4, 1, 1);
            blocker.transform.localScale = new Vector3(2, 3, .2f);
            yield return WaitState(EnemyState.Recovery);
            Check(playerHealth.CurrentHealth==100,"Solid arena geometry blocks a heavy hit through a wall.");
            Destroy(blocker);yield return null;

            PlacePlayer(brute.transform.position + Vector3.forward * 1.6f);
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse,new MouseState {buttons=1,position=new Vector2(800,450)});
            yield return new WaitForSecondsRealtime(.04f);
            InputSystem.QueueStateEvent(mouse,new MouseState {position=new Vector2(800,450)});
            yield return new WaitForSeconds(.45f);
            Check(hp.CurrentHealth==125 && Mathf.Approximately(c.RecoveryDuration,1.35f),
                "A real mouse attack lands through its animation event and extends the recovery punish window.");
            Check(c.IsRecoveryStaggered && player.GetComponent<PlayerMeleeAttack>().LastHitStaggeredHeavy &&
                phaseLabel.text == "反击命中", "Accepted recovery knockback changes the hit feedback and prompt.");

            ResetDuel();yield return WaitState(EnemyState.Windup);
            int id=brute.GetInstanceID();hp.TakeDamage(999);
            yield return new WaitForSeconds(.9f);
            Check(playerHealth.CurrentHealth==100 && !c.enabled,"Death cancels a pending slam.");
            yield return new WaitForSeconds(.3f);
            Check(!brute.gameObject.activeSelf && pool.AvailableCount==1,"Dead brute returns to its own pool.");
            brute=pool.Get(new Vector3(-4,1,0),Quaternion.identity);c=brute.Controller;hp=brute.GetComponent<Health>();
            Check(brute.GetInstanceID()==id && hp.CurrentHealth==150 && c.CurrentState==EnemyState.Idle && !c.IsArmored,
                "Reusing the same instance resets health, attack phase and armor.");
            Check(!brute.transform.Find("Heavy attack sector").GetComponent<MeshRenderer>().enabled,
                "Reused brute has no stale attack telegraph.");
            Check(!c.IsRecoveryStaggered, "Reused brute clears its counter confirmation.");

            // Normal attack cancellation is verified with real mouse and Space input.
            PlacePlayer(new Vector3(-4,1,1.6f));brute.Controller.enabled=false;
            player.transform.rotation=Quaternion.LookRotation(brute.transform.position-player.transform.position);
            var attack=player.GetComponent<PlayerMeleeAttack>();int attacks=0;attack.Attacked+=()=>attacks++;
            mouse.MakeCurrent();
            InputSystem.QueueStateEvent(mouse,new MouseState{buttons=1,position=new Vector2(800,450)});
            yield return new WaitForSecondsRealtime(.04f);
            InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(800,450)});
            yield return Press(Key.Space);
            attack.ApplyAttackDamage();yield return new WaitForSecondsRealtime(.28f);
            Check(attacks>=1 && hp.CurrentHealth==150,$"Dodge cancels an uncommitted player attack, including late animation events (attacks={attacks}, enemy HP={hp.CurrentHealth}).");
            brute.gameObject.SetActive(false);

            yield return VerifyDodgeBuffer();
            yield return VerifySwordChain();
            yield return VerifyChargedSword();

            // Exercise the authored encounter sequence through actual pooled spawns.
            SceneFlow.LoadGame();yield return null;
            while(GamePresentation.BlocksGameplay)yield return null;
            player=FindFirstObjectByType<PlayerMovement>();playerHealth=player.GetComponent<Health>();playerHealth.SetInvulnerable(true);
            spawner=FindFirstObjectByType<EnemyWaveSpawner>();
            var counts=new Dictionary<int,HashSet<int>>();var heavyCounts=new Dictionary<int,HashSet<int>>();
            bool checkedBlade = false;
            float deadline=Time.realtimeSinceStartup+35;
            while(!MatchResult.HasEnded && Time.realtimeSinceStartup<deadline)
            {
                AbyssHunter.World.ExpeditionTestDriver.Advance(player);
                if (!checkedBlade && spawner.CurrentWave == 1)
                {
                    if (spawner.ActiveEnemies < 2) { yield return null; continue; }
                    checkedBlade = true;
                    yield return AbyssHunter.Inventory.InventoryBundleVerification.VerifyOrdinaryBlade(player, PlacePlayer, Check);
                }
                foreach(var enemy in FindObjectsByType<PooledEnemy>(FindObjectsSortMode.None))
                {
                    int wave=spawner.CurrentWave;
                    if(!counts.ContainsKey(wave)){counts[wave]=new HashSet<int>();heavyCounts[wave]=new HashSet<int>();}
                    counts[wave].Add(enemy.GetInstanceID());if(enemy.Controller.IsHeavy)heavyCounts[wave].Add(enemy.GetInstanceID());
                    enemy.GetComponent<Health>().TakeDamage(999);
                }
                yield return new WaitForSecondsRealtime(.1f);
            }
            Check(counts.ContainsKey(1)&&counts[1].Count==2&&heavyCounts[1].Count==0,"Encounter 1 introduces two ordinary enemies.");
            Check(checkedBlade, "Ordinary blade duel ran with both first-encounter skeletons loaded.");
            Check(counts.ContainsKey(2)&&counts[2].Count==1&&heavyCounts[2].Count==1,"Encounter 2 isolates one heavy enemy.");
            Check(counts.ContainsKey(3)&&counts[3].Count==3&&heavyCounts[3].Count==1,"Encounter 3 mixes one heavy and two ordinary enemies.");
            yield return new WaitForSecondsRealtime(1);
            Check(GamePresentation.Current.State==GamePresentation.ScreenState.Result && GamePresentation.Current.DefeatedCount==6,
                "Mixed encounters complete with six correct defeat counts and victory.");
        }
        private IEnumerator VerifyFlameWard()
        {
            var lamp = player.GetComponentInChildren<LastLight>();
            var label = GamePresentation.Current.GetComponentsInChildren<UnityEngine.UI.Text>().Single(t => t.name == "Flame ward");
            ResetDuel();
            yield return WaitState(EnemyState.Windup);
            while (brute.Controller.PhaseElapsed < .45f) yield return null;
            yield return Press(Key.F);
            Check(lamp.WardActive && lamp.Energy >= 50 && lamp.Energy < 53, "F spends half of a full lamp and raises the ward.");
            yield return WaitState(EnemyState.Recovery);
            yield return null;
            Check(!lamp.WardActive && lamp.JustBlocked && playerHealth.CurrentHealth == 100 && label.text.Contains("挡下"),
                "The ward consumes a committed heavy strike and confirms the block on the HUD.");
            playerHealth.TakeDamage(9);
            Check(playerHealth.CurrentHealth == 91, "A second hit after a block deals normal damage.");
            PlacePlayer(new Vector3(-4,1,9));
            GamePresentation.Current.ShowPause();
            float energy = lamp.Energy, cooldown = lamp.CooldownRemaining;
            yield return Press(Key.F);
            Check(lamp.Energy == energy && lamp.CooldownRemaining == cooldown, "Pause freezes lamp recovery and cooldown and ignores F.");
            GamePresentation.Current.Resume();
            yield return Press(Key.F);
            Check(!lamp.WardActive && lamp.Energy >= energy, "An early F cannot bypass the ward cooldown.");
            brute.Controller.enabled = false;
            while (lamp.CooldownRemaining > 0) yield return null;
            yield return Press(Key.F);
            Check(lamp.WardActive && lamp.Energy < 30, "Cooldown ends in game time and a second cast pays its full cost.");
            yield return new WaitForSeconds(.9f);
            Check(!lamp.WardActive && !lamp.JustBlocked, "An unused ward expires without reporting a block.");
            while (lamp.CooldownRemaining > 0) yield return null;
            yield return Press(Key.F);
            Check(!lamp.WardActive && !lamp.HasEnergy && lamp.CooldownRemaining == 0 && label.text.Contains("恢复"),
                "Insufficient lamp energy prevents casting after cooldown and shows recovery on the HUD.");
            while (!lamp.HasEnergy) yield return null;
            yield return Press(Key.F);
            Check(lamp.WardActive, "Natural energy recovery restores a cast.");
            brute.Controller.enabled = true;
        }

        private IEnumerator ClickAttack()
        {
            mouse.MakeCurrent();
            var pointer = new Vector2(Screen.width * .5f, Screen.height * .5f);
            InputSystem.QueueStateEvent(mouse, new MouseState { buttons = 1, position = pointer });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer });
            yield return null;
        }

        private IEnumerator VerifySwordChain()
        {
            var target = new GameObject("Sword contact target");
            target.transform.position = player.transform.position + player.transform.forward * 1.2f + Vector3.up;
            target.AddComponent<SphereCollider>();
            target.AddComponent<BoxCollider>();
            var hp = target.AddComponent<Health>();
            var attack = player.GetComponent<PlayerMeleeAttack>();
            int[] expected = { 75, 50, 14 };
            for (int step = 1; step <= 3; step++)
            {
                yield return ClickAttack();
                yield return new WaitForSeconds(.54f);
                Check(attack.SwordStep == step && hp.CurrentHealth == expected[step - 1],
                    $"Sword step {step} lands once across two colliders (step={attack.SwordStep}, HP={hp.CurrentHealth}).");
            }
            hp.RestoreFullHealth();
            yield return new WaitForSeconds(.8f);
            yield return ClickAttack();
            yield return new WaitForSeconds(.52f);
            yield return ClickAttack();
            yield return Press(Key.Space);
            yield return new WaitForSeconds(.35f);
            Check(attack.SwordStep == 0 && hp.CurrentHealth == 75, "Dodging the second swing cancels contact and resets the chain.");
            Destroy(target);
        }

        private IEnumerator VerifyChargedSword()
        {
            yield return new WaitForSeconds(1);
            var attack = player.GetComponent<PlayerMeleeAttack>();
            var target = new GameObject("Heavy sword contact");
            target.transform.position = player.transform.position + player.transform.forward * 1.2f + Vector3.up;
            target.AddComponent<SphereCollider>();
            target.AddComponent<BoxCollider>();
            var hp = target.AddComponent<Health>();
            void Hold(bool down) => InputSystem.QueueStateEvent(mouse, new MouseState { buttons = (ushort)(down ? 2 : 0) });
            mouse.MakeCurrent();
            Hold(true); yield return new WaitForSeconds(.2f);
            Check(attack.IsCharging && hp.CurrentHealth == 100, "Right press winds up without inflicting contact damage.");
            Hold(false); yield return new WaitForSeconds(.3f);
            Check(!attack.IsCharging && hp.CurrentHealth == 100, "Early release abandons the heavy swing.");
            Hold(true); yield return new WaitForSeconds(.65f);
            Check(attack.ChargeProgress == 1 && hp.CurrentHealth == 100, "Full charge waits for release.");
            Hold(false); yield return null;
            attack.ApplyAttackDamage();
            Check(hp.CurrentHealth == 100, "An animation event cannot prematurely commit the heavy strike.");
            yield return new WaitForSeconds(.5f);
            attack.ApplyAttackDamage();
            Check(hp.CurrentHealth == 42 && attack.SwordStep == 0, "Heavy contact deals 58 once across two colliders independently of the light combo.");
            yield return new WaitForSeconds(.5f);
            Hold(true); yield return new WaitForSeconds(.65f);
            yield return Press(Key.Space);
            Hold(false); yield return new WaitForSeconds(.4f);
            Check(!attack.IsCharging && hp.CurrentHealth == 42, "Dodge cancels a primed heavy strike before release.");
            Destroy(target);
        }

        private IEnumerator VerifyDodgeBuffer()
        {
            var cooldown = typeof(PlayerMovement).GetField("nextDodgeTime", BindingFlags.Instance | BindingFlags.NonPublic);
            int dodges = 0;
            Action count = () => dodges++;
            player.DodgeStarted += count;
            // Isolate timing from the preceding duel; input still goes through the real Input System.
            cooldown.SetValue(player, Time.time + .1f);
            yield return Press(Key.Space);
            Check(dodges == 0, "Buffered dodge does not bypass the remaining cooldown.");
            yield return new WaitForSeconds(.12f);
            Check(dodges == 1 && player.IsDodging && playerHealth.IsInvulnerable,
                "Space near cooldown end starts exactly one dodge with invulnerability.");
            yield return new WaitForSeconds(.3f);
            Check(!player.IsDodging && !playerHealth.IsInvulnerable, "Buffered dodge ends its invulnerability normally.");
            yield return new WaitForSeconds(.6f);
            Check(dodges == 1, "Consumed dodge input does not repeat after cooldown.");
            cooldown.SetValue(player, Time.time + .4f);
            yield return Press(Key.Space);
            yield return new WaitForSeconds(.5f);
            Check(dodges == 1, "An early dodge press expires instead of firing much later.");
            cooldown.SetValue(player, Time.time + .1f);
            yield return Press(Key.Space);
            GamePresentation.Current.ShowPause();
            yield return new WaitForSecondsRealtime(.2f);
            GamePresentation.Current.Resume();
            yield return new WaitForSeconds(.2f);
            Check(dodges == 1, "Pause clears buffered input before resuming gameplay.");
            cooldown.SetValue(player, Time.time);
            yield return Press(Key.Space);
            Check(player.IsDodging, "Ready dodge starts immediately.");
            player.enabled = false;
            Check(!player.IsDodging && !playerHealth.IsInvulnerable, "Disabling movement clears active dodge and invulnerability.");
            player.enabled = true;
            yield return new WaitForSeconds(.9f);
            Check(dodges == 2 && !player.IsDodging, "Re-enabling movement does not replay a stale dodge.");
            player.DodgeStarted -= count;
        }
        private void OnDestroy()=>Application.logMessageReceived-=OnLog;
    }
}
#endif
