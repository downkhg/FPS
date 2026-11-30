using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FPS ↔ RTS 하이브리드 전용 테스트 씬(RtsHybridTestScene) 부트스트랩 컴포넌트
/// 런타임 동적 생성(Instantiate / CreatePrimitive / new Material / AddComponent) 없이,
/// 씬과 인스펙터에 미리 배치·등록된 유닛 리스트와 공유 머티리얼 에셋을 사용해 초기화합니다.
/// </summary>
public class RtsHybridTestBootstrap : MonoBehaviour
{
    [Header("Test Scene Startup Settings")]
    [Tooltip("체크 시 타이틀 화면을 건너뛰고 바로 플레이 화면으로 진입")]
    [SerializeField]
    private bool m_bSkipTitleOnStart = true;

    [Tooltip("체크 시 시작하자마자 RTS 전술 모드로 진입")]
    [SerializeField]
    private bool m_bStartInRtsMode = true;

    [Header("Pre-Registered Scene Units (인스펙터에서 직접 조작)")]
    [SerializeField]
    private Player m_cCommanderPc;

    [SerializeField]
    private List<Player> m_listAllySquad = new List<Player>();

    [SerializeField]
    private List<Player> m_listEnemyUnits = new List<Player>();

    [Header("Pre-Baked Role Marker Materials (에셋 참조)")]
    [SerializeField]
    private Material m_matCommanderMarker;

    [SerializeField]
    private Material m_matAllyMarker;

    [SerializeField]
    private Material m_matEnemyMarker;

    private bool m_bBootstrapped = false;

    private void Start()
    {
        if (m_bBootstrapped) return;
        m_bBootstrapped = true;

        InitializeRegisteredUnits();

        GUIManager cGui = GUIManager.s_cInstance;
        if (m_bSkipTitleOnStart && cGui != null)
        {
            if (m_bStartInRtsMode && PlayModeManager.s_cInstance != null)
            {
                PlayModeManager.s_cInstance.SwitchToRts();
            }
            else
            {
                cGui.SetGuiScene(cGui.InGameSceneName);
            }

            cGui.ShowNoticeToast("RTS HYBRID TEST READY - Press [Tab] to toggle FPS / RTS", 4.0f);
        }
    }

    private void InitializeRegisteredUnits()
    {
        Player cPc = m_cCommanderPc != null
            ? m_cCommanderPc
            : (GameManager.s_cInstance != null ? GameManager.s_cInstance.CurrentPlayer : null);

        if (cPc != null)
        {
            cPc.gameObject.tag = "Player";
            RtsUnitAgent cPcAgent = cPc.GetComponent<RtsUnitAgent>();
            if (cPcAgent != null)
            {
                cPcAgent.IsAlly = true;
                cPcAgent.SetRoleMarker(m_matCommanderMarker, true);
            }
        }

        if (m_listAllySquad != null)
        {
            for (int i = 0; i < m_listAllySquad.Count; i++)
            {
                ConfigurePrePlacedNpc(m_listAllySquad[i], true, "Ally", "Enemy", "Dummie", m_matAllyMarker);
            }
        }

        if (m_listEnemyUnits != null)
        {
            for (int i = 0; i < m_listEnemyUnits.Count; i++)
            {
                ConfigurePrePlacedNpc(m_listEnemyUnits[i], false, "Enemy", "Player", "Ally", m_matEnemyMarker);
            }
        }
    }

    private void ConfigurePrePlacedNpc(
        Player _cNpc,
        bool _bIsAlly,
        string _strTag,
        string _strPrimaryTargetTag,
        string _strSecondaryTargetTag,
        Material _matMarker)
    {
        if (_cNpc == null) return;

        if (!string.IsNullOrEmpty(_strTag))
        {
            _cNpc.gameObject.tag = _strTag;
        }

        _cNpc.IsPlayer = false;
        _cNpc.EnsureComponents();
        _cNpc.Initialize(null, null);

        AIController cAi = _cNpc.GetComponent<AIController>();
        if (cAi != null)
        {
            cAi.m_strPrimaryTargetTag = _strPrimaryTargetTag;
            cAi.m_strSecondaryTargetTag = _strSecondaryTargetTag;
        }

        RtsUnitAgent cAgent = _cNpc.GetComponent<RtsUnitAgent>();
        if (cAgent != null)
        {
            cAgent.IsAlly = _bIsAlly;
            cAgent.SetSelected(false);
            cAgent.SetRoleMarker(_matMarker, true);
        }
    }
}
