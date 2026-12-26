using UnityEngine;
using UnityEngine.InputSystem;

namespace Ember
{
    /// <summary>
    /// CombatLab-only lab controls: R resets the whole lab, H applies a 10-point test hit to the player.
    /// Also shows a small debug overlay in the corner (4 lines max).
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class CombatLab : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Health playerHealth;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private TrainingDummy[] dummies;
        [SerializeField] private HitStop hitStop;
        [SerializeField] private HitFeedback playerFeedback;

        private bool subscribed;
        private int lastDamage;
        private string lastDamageSource = "None";
        private GUIStyle boxStyle;

        public PlayerController Player => player;
        public PlayerCombat Combat => combat;
        public Health PlayerHealth => playerHealth;
        public TrainingDummy[] Dummies => dummies;
        public int LastDamage => lastDamage;
        public string LastDamageSource => lastDamageSource;

        private void OnEnable()
        {
            if (playerHealth != null && !subscribed)
            {
                playerHealth.Damaged += OnPlayerDamaged;
                subscribed = true;
            }
        }

        private void OnDisable()
        {
            if (playerHealth != null && subscribed)
            {
                playerHealth.Damaged -= OnPlayerDamaged;
            }
            subscribed = false;
        }

        private void OnPlayerDamaged(DamageInfo hit, int applied)
        {
            lastDamage = applied;
            lastDamageSource = string.IsNullOrEmpty(hit.attackId) ? "Hit" : hit.attackId;
        }

        private void Update()
        {
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }
            if (kb.rKey.wasPressedThisFrame)
            {
                ResetLab();
            }
            if (kb.hKey.wasPressedThisFrame && playerHealth != null && playerHealth.IsAlive)
            {
                GameObject source = player != null ? player.gameObject : gameObject;
                Vector3 point = player != null ? player.transform.position : transform.position;
                Vector3 direction = player != null ? player.Facing : Vector3.forward;
                DamageInfo hit = new DamageInfo(source, 0, "DebugH", 10, point, direction);
                playerHealth.TryApplyDamage(in hit);
            }
        }

        /// <summary>R / test entry: resets player, camera, dummies, HP, state, timers, caches, feedback and input.</summary>
        public event System.Action ResetCompleted;
        public void ResetLab()
        {
            if (player != null)
            {
                player.ResetForLab(Vector3.zero, Quaternion.identity);
            }
            if (playerHealth != null)
            {
                playerHealth.ResetToFull();
            }
            if (hitStop != null)
            {
                hitStop.ResetState();
            }
            if (dummies != null)
            {
                for (int i = 0; i < dummies.Length; i++)
                {
                    if (dummies[i] != null)
                    {
                        dummies[i].ResetDummy();
                    }
                }
            }
            if (cameraFollow != null)
            {
                cameraFollow.SnapToTarget();
            }
            if (playerFeedback != null)
            {
                playerFeedback.ResetFeedback();
            }
            lastDamage = 0;
            lastDamageSource = "None";
            ResetCompleted?.Invoke();
        }

        private void OnGUI()
        {
            if(boxStyle==null)boxStyle=new GUIStyle(GUI.skin.label){fontSize=16};
            var old=GUI.matrix;
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            GUI.Box(new Rect(8,8,530,126),"");
            string hp=playerHealth?$"生命 {playerHealth.Current}/{playerHealth.Max}":"生命 -";
            string attack=combat?$"{ZhUI.Attack(combat.AttackId)}  #{combat.SwingId}  {ZhUI.Phase(combat.Phase)}":"";
            string heavy=combat?$"重击冷却 {combat.HeavyRemaining:F2} 秒":"";
            ZhUI.Draw(new Rect(18,14,508,27),hp+"    "+attack+"    "+heavy,boxStyle);
            string damage=lastDamage>0?$"-{lastDamage}（{ZhUI.Attack(lastDamageSource)}）":"无";
            ZhUI.Draw(new Rect(18,42,508,27),"上次受伤："+damage+"      H  测试受伤      R  重置",boxStyle);
            for(int i=0;i<4;i++){
                var d=dummies!=null&&i<dummies.Length?dummies[i]:null;
                string v=d&&d.Health?$"{d.Health.Current}/{d.Health.Max}":"-";
                ZhUI.Draw(new Rect(18+i%2*256,70+i/2*28,240,27),$"训练靶 {(char)('A'+i)}   {v}",boxStyle);
            }
            GUI.matrix=old;
        }
    }
}
