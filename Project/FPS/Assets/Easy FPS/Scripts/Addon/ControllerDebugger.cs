using UnityEngine;
using UnityEngine.Serialization;

public class ControllerDebugger : MonoBehaviour
{
    [Header("Toggle Settings")]
    [Tooltip("디버그 GUI 표시 여부 (F1 키로 토글 가능)")]
    [FormerlySerializedAs("showDebugGUI")]
    public bool m_bShowDebugGUI = true;

    [FormerlySerializedAs("toggleKey")]
    public KeyCode m_eToggleKey = KeyCode.F1;

    [Header("Texture Registry Settings")]
    [Tooltip("프로젝트에 등록된 텍스처를 조회할 레지스트리 참조")]
    [SerializeField]
    private TextureRegistry m_cTextureRegistry;

    [Tooltip("인스펙터에서 호출할 배경 텍스처 ID")]
    [SerializeField]
    private string m_strBoxBgTextureId = "DebugPanelBg";

    [Header("Target References (인스펙터에서 직접 확인 및 조작)")]
    [FormerlySerializedAs("playerController")]
    public PlayerController m_cPlayerController;

    [FormerlySerializedAs("aiController")]
    public AIController m_cAiController;

    private Player m_cPlayer;
    private Player m_cAiNpc;
    private float m_fSearchTimer = 0f;
    private const float SEARCH_INTERVAL = 1.0f;

    private GUIStyle m_cBoxStyle;
    private GUIStyle m_cHeaderStyle;
    private GUIStyle m_cLabelStyle;
    private GUIStyle m_cBtnStyle;
    private bool m_bStylesInitialized = false;

    void Start()
    {
        CacheTargetPlayers();
    }

    void Update()
    {
        // F1 키로 디버그 창 토글
        if (Input.GetKeyDown(m_eToggleKey))
        {
            m_bShowDebugGUI = !m_bShowDebugGUI;
        }

        // F2 키로 테스트용 RTS UI <-> FPS UI 토글 (플레이 화면에서만 동작)
        if (m_bShowDebugGUI && Input.GetKeyDown(KeyCode.F2))
        {
            if (GUIManager.s_cInstance != null && GUIManager.s_cInstance.IsPlayableSceneActive)
            {
                GUIManager.s_cInstance.ToggleRtsTestView();
            }
        }

        if (m_cPlayerController == null || m_cAiController == null)
        {
            m_fSearchTimer -= Time.unscaledDeltaTime;
            if (m_fSearchTimer <= 0f)
            {
                m_fSearchTimer = SEARCH_INTERVAL;
                CacheTargetPlayers();
            }
        }
    }

    private void CacheTargetPlayers()
    {
        if (m_cPlayerController == null && GameManager.s_cInstance != null && GameManager.s_cInstance.CurrentPlayer != null)
        {
            m_cPlayerController = GameManager.s_cInstance.CurrentPlayer.GetComponent<PlayerController>();
        }
        if (m_cPlayerController != null && m_cPlayer == null)
        {
            m_cPlayer = m_cPlayerController.GetComponent<Player>();
        }

        if (m_cAiController == null && GameManager.s_cInstance != null && GameManager.s_cInstance.CurrentNpc != null)
        {
            m_cAiController = GameManager.s_cInstance.CurrentNpc.GetComponent<AIController>();
        }
        if (m_cAiController != null && m_cAiNpc == null)
        {
            m_cAiNpc = m_cAiController.GetComponent<Player>();
        }
    }

    private void InitStyles()
    {
        if (m_bStylesInitialized) return;

        m_cBoxStyle = new GUIStyle(GUI.skin.box);
        TextureRegistry cRegistry = m_cTextureRegistry != null ? m_cTextureRegistry : TextureRegistry.s_cInstance;
        Texture2D texBg = cRegistry != null ? cRegistry.GetTexture(m_strBoxBgTextureId) : null;
        if (texBg != null)
        {
            m_cBoxStyle.normal.background = texBg;
        }

        m_cHeaderStyle = new GUIStyle(GUI.skin.label);
        m_cHeaderStyle.fontSize = 14;
        m_cHeaderStyle.fontStyle = FontStyle.Bold;
        m_cHeaderStyle.normal.textColor = Color.yellow;

        m_cLabelStyle = new GUIStyle(GUI.skin.label);
        m_cLabelStyle.fontSize = 12;
        m_cLabelStyle.normal.textColor = Color.white;

        m_cBtnStyle = new GUIStyle(GUI.skin.button);
        m_cBtnStyle.fontSize = 11;
        m_cBtnStyle.normal.textColor = Color.cyan;

        m_bStylesInitialized = true;
    }

    void OnGUI()
    {
        if (!m_bShowDebugGUI) return;
        if (GUIManager.s_cInstance != null && !GUIManager.s_cInstance.IsPlayableSceneActive) return;

        InitStyles();

        GUI.color = Color.white;
        GUI.Label(new Rect(10, 5, 620, 20), $"[F1] 디버그 GUI | [Tab / F2] FPS↔RTS 전환 (모드: {PlayModeManager.s_cInstance?.CurrentModeName} / 씬: {GUIManager.s_cInstance?.CurrentSceneName})", m_cLabelStyle);

        DrawPlayerDebugPanel(new Rect(10, 30, 280, 355));
        DrawAIDebugPanel(new Rect(Screen.width - 290, 30, 280, 420));
    }

    private void DrawPlayerDebugPanel(Rect _sRect)
    {
        GUI.Box(_sRect, GUIContent.none, m_cBoxStyle);

        GUILayout.BeginArea(new Rect(_sRect.x + 10, _sRect.y + 10, _sRect.width - 20, _sRect.height - 20));
        GUILayout.Label("PLAYER CONTROLLER", m_cHeaderStyle);
        GUILayout.Space(5);

        if (m_cPlayerController != null)
        {
            Player cPlayer = m_cPlayer != null ? m_cPlayer : m_cPlayerController.GetComponent<Player>();
            PlayerMovementScript cPms = cPlayer != null ? cPlayer.PmS : null;
            GunScript cGun = cPlayer != null ? cPlayer.Gun : null;

            Color sStateColor = GetPlayerStateColor(m_cPlayerController.CurrentState);
            GUI.color = sStateColor;
            GUILayout.Label($"State: [{m_cPlayerController.CurrentState}]", m_cHeaderStyle);
            GUI.color = Color.white;

            if (cPms != null)
            {
                GUILayout.Label($"Speed: {cPms.CurrentSpeed:F1} (Max: {cPms.MaxSpeed})", m_cLabelStyle);
                GUILayout.Label($"Grounded: {cPms.Grounded}", m_cLabelStyle);
            }

            if (cPlayer != null)
            {
                string strGunName = (cGun != null) ? cGun.gameObject.name : "None";
                GUILayout.Label($"HP: {cPlayer.CurrentHp:F0} / {cPlayer.MaxHp:F0}", m_cLabelStyle);
                GUILayout.Label($"Current Gun [{cPlayer.CurrentWeaponIndex}/{cPlayer.Weapons.Count}]: {strGunName}", m_cLabelStyle);
            }

            if (cGun != null)
            {
                GUILayout.Label($"Ammo: {cGun.BulletsInTheGun} / {cGun.BulletsIHave}", m_cLabelStyle);
                GUILayout.Label($"Reloading: {cGun.IsReloading} | Style: {cGun.CurrentStyle}", m_cLabelStyle);
            }

            GUILayout.Space(10);
            GUILayout.Label("── 강제 상태 전환 테스트 ──", m_cLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Idle", m_cBtnStyle)) m_cPlayerController.SetState(PlayerController.PlayerState.Idle);
            if (GUILayout.Button("Move", m_cBtnStyle)) m_cPlayerController.SetState(PlayerController.PlayerState.Move);
            if (GUILayout.Button("Attack", m_cBtnStyle)) m_cPlayerController.SetState(PlayerController.PlayerState.Attack);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Reload", m_cBtnStyle)) m_cPlayerController.SetState(PlayerController.PlayerState.Reload);
            if (GUILayout.Button("Melee", m_cBtnStyle)) m_cPlayerController.SetState(PlayerController.PlayerState.Melee);
            if (GUILayout.Button("NextGun", m_cBtnStyle)) cPlayer?.NextWeapon();
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Damage(-25)", m_cBtnStyle)) cPlayer?.TakeDamage(25f);
            if (GUILayout.Button("GameOver", m_cBtnStyle)) GUIManager.s_cInstance?.ShowGameOver("DEBUG GAME OVER TRIGGERED");
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            string strRtsBtnLabel = (GUIManager.s_cInstance != null && GUIManager.s_cInstance.CurrentSceneName == GUIManager.s_cInstance.RtsSceneName)
                ? "FPS UI (Test)"
                : "RTS UI (Test)";
            if (GUILayout.Button(strRtsBtnLabel, m_cBtnStyle)) GUIManager.s_cInstance?.ToggleRtsTestView();
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("PlayerController를 찾을 수 없습니다.", m_cLabelStyle);
        }

        GUILayout.EndArea();
    }

    private void DrawAIDebugPanel(Rect _sRect)
    {
        GUI.Box(_sRect, GUIContent.none, m_cBoxStyle);

        GUILayout.BeginArea(new Rect(_sRect.x + 10, _sRect.y + 10, _sRect.width - 20, _sRect.height - 20));
        GUILayout.Label("AI NPC CONTROLLER", m_cHeaderStyle);
        GUILayout.Space(5);

        if (m_cAiController != null)
        {
            Player cNpc = m_cAiNpc != null ? m_cAiNpc : m_cAiController.GetComponent<Player>();
            GunScript cGun = cNpc != null ? cNpc.Gun : null;

            Color sStateColor = GetAIStateColor(m_cAiController.CurrentState);
            GUI.color = sStateColor;
            GUILayout.Label($"State: [{m_cAiController.CurrentState}]", m_cHeaderStyle);
            GUI.color = Color.white;

            if (m_cAiController.m_trCurrentTarget != null)
            {
                float fDist = Vector3.Distance(m_cAiController.transform.position, m_cAiController.m_trCurrentTarget.position);
                GUILayout.Label($"Target: {m_cAiController.m_trCurrentTarget.name}", m_cLabelStyle);
                GUILayout.Label($"Distance: {fDist:F2}m", m_cLabelStyle);

                if (fDist <= m_cAiController.m_fMeleeAttackRange)
                    GUILayout.Label("▶ 범위: [초근접 (Melee)]", m_cLabelStyle);
                else if (fDist >= m_cAiController.m_fSniperRangeMin)
                    GUILayout.Label("▶ 범위: [저격 사거리 (Snipe)]", m_cLabelStyle);
                else if (fDist <= m_cAiController.m_fNormalRangeMax)
                    GUILayout.Label("▶ 범위: [일반 사거리 (Normal)]", m_cLabelStyle);
                else
                    GUILayout.Label("▶ 범위: [사거리 밖 (Chase)]", m_cLabelStyle);
            }
            else
            {
                GUILayout.Label("Target: 없음 (탐색 중)", m_cLabelStyle);
            }

            GUILayout.Space(5);
            GUILayout.Label($"탐지:{m_cAiController.m_fDetectionRadius}m | 저격≥{m_cAiController.m_fSniperRangeMin}m | 일반≤{m_cAiController.m_fNormalRangeMax}m | 근접≤{m_cAiController.m_fMeleeAttackRange}m", m_cLabelStyle);

            if (cNpc != null)
            {
                string strGunName = (cGun != null) ? cGun.gameObject.name : "None";
                GUILayout.Label($"Current Gun [{cNpc.CurrentWeaponIndex}/{cNpc.Weapons.Count}]: {strGunName}", m_cLabelStyle);
            }

            if (cGun != null)
            {
                GUILayout.Label($"Ammo: {cGun.BulletsInTheGun} / {cGun.BulletsIHave}", m_cLabelStyle);
            }

            GUILayout.Space(10);
            GUILayout.Label("── AI 강제 상태 전환 테스트 ──", m_cLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Idle", m_cBtnStyle)) m_cAiController.SetState(AIController.AIState.Idle);
            if (GUILayout.Button("Chase", m_cBtnStyle)) m_cAiController.SetState(AIController.AIState.Chase);
            if (GUILayout.Button("Snipe", m_cBtnStyle)) m_cAiController.SetState(AIController.AIState.Snipe);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Normal", m_cBtnStyle)) m_cAiController.SetState(AIController.AIState.NormalAttack);
            if (GUILayout.Button("Melee", m_cBtnStyle)) m_cAiController.SetState(AIController.AIState.Melee);
            GUILayout.EndHorizontal();

            GUILayout.Space(5);
            GUILayout.Label("── 무기 교체 테스트 ──", m_cLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("0: 단발/저격총", m_cBtnStyle)) cNpc?.SwitchWeapon(0);
            if (GUILayout.Button("1: 연사/일반총", m_cBtnStyle)) cNpc?.SwitchWeapon(1);
            GUILayout.EndHorizontal();
        }
        else
        {
            GUILayout.Label("AIController를 찾을 수 없습니다.", m_cLabelStyle);
        }

        GUILayout.EndArea();
    }

    private Color GetPlayerStateColor(PlayerController.PlayerState _eState)
    {
        switch (_eState)
        {
            case PlayerController.PlayerState.Idle: return Color.gray;
            case PlayerController.PlayerState.Move: return Color.green;
            case PlayerController.PlayerState.Attack: return Color.red;
            case PlayerController.PlayerState.Reload: return Color.yellow;
            case PlayerController.PlayerState.Melee: return new Color(1f, 0.5f, 0f);
            default: return Color.white;
        }
    }

    private Color GetAIStateColor(AIController.AIState _eState)
    {
        switch (_eState)
        {
            case AIController.AIState.Idle: return Color.gray;
            case AIController.AIState.Chase: return Color.yellow;
            case AIController.AIState.Snipe: return Color.cyan;
            case AIController.AIState.NormalAttack: return Color.red;
            case AIController.AIState.Melee: return new Color(1f, 0.5f, 0f);
            default: return Color.white;
        }
    }
}
