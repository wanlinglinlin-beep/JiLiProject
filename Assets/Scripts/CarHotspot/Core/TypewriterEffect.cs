using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace CarHotspot.Core
{
    /// <summary>
    /// 支持 UGUI Text 和 TextMeshProUGUI 的打字机效果
    ///</summary>
    public class TypewriterEffect : MonoBehaviour
    {
        [Header("Settings")]
        [Tooltip("每秒打印的字符数量")]
        public float charactersPerSecond = 20f;
        
        [Tooltip("是否循环播放打字效果")]
        public bool loop = false;
        
        [Tooltip("循环播放时的间歇时间（秒）")]
        public float delayBetweenLoops = 1f;

        [Tooltip("勾选后，会在 OnEnable 时自动播放")]
        public bool playOnEnable = true;

        private Text _uiText;
        private TMP_Text _tmpText;
        private string _fullText;
        private Coroutine _typewriterCoroutine;

        private void Awake()
        {
            _uiText = GetComponent<Text>();
            _tmpText = GetComponent<TMP_Text>();

            // 缓存初始文本
            if (_uiText != null)
            {
                _fullText = _uiText.text;
                _uiText.text = "";
            }
            else if (_tmpText != null)
            {
                _fullText = _tmpText.text;
                _tmpText.maxVisibleCharacters = 0;
            }
        }

        private void OnEnable()
        {
            if (playOnEnable && !string.IsNullOrEmpty(_fullText))
            {
                Play();
            }
        }

        private void OnDisable()
        {
            Stop();
        }

        /// <summary>
        /// 停止打字效果
        /// </summary>
        public void Stop()
        {
            if (_typewriterCoroutine != null)
            {
                StopCoroutine(_typewriterCoroutine);
                _typewriterCoroutine = null;
            }
        }

        /// <summary>
        /// 重置并开始播放缓存的文本
        /// </summary>
        public void Play()
        {
            Play(_fullText);
        }

        /// <summary>
        /// 重置并开始播放给定的一段新文本
        /// </summary>
        /// <param name="newText">新的文本内容</param>
        public void Play(string newText)
        {
            if (string.IsNullOrEmpty(newText))
            {
                if (_uiText) _uiText.text = "";
                if (_tmpText) _tmpText.maxVisibleCharacters = 0;
                return;
            }
            
            _fullText = newText;
            
            Stop();
            _typewriterCoroutine = StartCoroutine(TypeTextCoroutine());
        }

        /// <summary>
        /// 直接显示所有文本，跳过打字过程
        /// </summary>
        public void ShowAll()
        {
            Stop();
            if (_uiText != null)
            {
                _uiText.text = _fullText;
            }
            else if (_tmpText != null)
            {
                _tmpText.text = _fullText;
                _tmpText.maxVisibleCharacters = 99999; // 使用一个极大值确保全部显示
            }
        }

        private IEnumerator TypeTextCoroutine()
        {
            do
            {
                float charsPerSec = charactersPerSecond > 0f ? charactersPerSecond : 20f;

                if (_uiText != null)
                {
                    _uiText.text = "";
                    int totalCharacters = _fullText.Length;
                    float timer = 0f;
                    int currentCount = 0;
                    
                    while (currentCount < totalCharacters)
                    {
                        timer += Time.deltaTime;
                        currentCount = Mathf.FloorToInt(timer * charsPerSec);
                        
                        if (currentCount > totalCharacters)
                        {
                            currentCount = totalCharacters;
                        }
                        
                        _uiText.text = _fullText.Substring(0, currentCount);
                        yield return null;
                    }
                }
                else if (_tmpText != null)
                {
                    _tmpText.text = _fullText;
                    // 强制更新文本网格数据，以便获取准确的字符数量（避免把富文本标签当作字符）
                    _tmpText.ForceMeshUpdate();
                    
                    int totalVisibleCharacters = _tmpText.textInfo.characterCount;
                    _tmpText.maxVisibleCharacters = 0;
                    
                    float timer = 0f;
                    int currentCount = 0;
                    
                    while (currentCount < totalVisibleCharacters)
                    {
                        timer += Time.deltaTime;
                        currentCount = Mathf.FloorToInt(timer * charsPerSec);
                        
                        if (currentCount > totalVisibleCharacters)
                        {
                            currentCount = totalVisibleCharacters;
                        }

                        _tmpText.maxVisibleCharacters = currentCount;
                        yield return null;
                    }
                }
                
                if (loop)
                {
                    yield return new WaitForSeconds(delayBetweenLoops);
                }

            } while (loop);
            
            _typewriterCoroutine = null;
        }
    }
}
