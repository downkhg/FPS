using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 프로젝트에 미리 저장된 Texture2D 에셋들을 인스펙터에 등록하고,
/// 런타임 할당(new Texture2D) 없이 문자열 ID로 조회하는 텍스처 레지스트리 컴포넌트
/// </summary>
public class TextureRegistry : MonoBehaviour
{
    public static TextureRegistry s_cInstance;

    [Serializable]
    public struct TextureEntry
    {
        public string m_strTextureId;
        public Texture2D m_texAsset;
    }

    [Header("Registered Texture Assets")]
    [SerializeField]
    private List<TextureEntry> m_listTextures = new List<TextureEntry>();

    private readonly Dictionary<string, Texture2D> m_dictTextures = new Dictionary<string, Texture2D>();
    private bool m_bIsInitialized = false;

    private void Awake()
    {
        if (s_cInstance != null && s_cInstance != this)
        {
            return;
        }
        s_cInstance = this;
        Initialize();
    }

    public void Initialize()
    {
        if (m_bIsInitialized) return;
        m_bIsInitialized = true;
        s_cInstance = this;

        RebuildDictionary();
    }

    public void RebuildDictionary()
    {
        m_dictTextures.Clear();
        if (m_listTextures == null) return;

        for (int i = 0; i < m_listTextures.Count; i++)
        {
            TextureEntry sEntry = m_listTextures[i];
            if (!string.IsNullOrEmpty(sEntry.m_strTextureId) && sEntry.m_texAsset != null)
            {
                m_dictTextures[sEntry.m_strTextureId] = sEntry.m_texAsset;
            }
        }
    }

    /// <summary>
    /// 인스펙터에 등록된 ID로 텍스처 에셋을 조회합니다.
    /// </summary>
    public Texture2D GetTexture(string _strTextureId)
    {
        if (!m_bIsInitialized)
        {
            Initialize();
        }

        if (string.IsNullOrEmpty(_strTextureId)) return null;

        if (m_dictTextures.TryGetValue(_strTextureId, out Texture2D texFound))
        {
            return texFound;
        }
        return null;
    }
}
