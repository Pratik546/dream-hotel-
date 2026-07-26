using System;
using System.Collections;
using System.Reflection;
using TMPro;
using UnityEngine;

namespace DreamHotel.UnlockSystem
{
    [RequireComponent(typeof(Collider))]
    public class UnlockPad : MonoBehaviour
    {
        [Header("Identity")]
        [Tooltip("Shown on the floor, e.g. PIZZA MACHINE")]
        [SerializeField] private string title = "PIZZA MACHINE";

        [Tooltip("Unique ID used for saving and progression ordering.")]
        [SerializeField] private int padId = 1;

        [Tooltip("The next unlock pad that should become visible after this one is completed.")]
        [SerializeField] private UnlockPad nextUnlockPad;

        [Tooltip("The GameObject that becomes active when unlocked.")]
        [SerializeField] private GameObject targetObject;

        [Tooltip("If true, the pad GameObject is destroyed on unlock; otherwise it is disabled.")]
        [SerializeField] private bool destroyPadOnUnlock = true;

        [Header("Cost")]
        [Tooltip("Full price to unlock. Sets Remaining on Awake when it is 0.")]
        [SerializeField] private int totalCost = 250;

        [Tooltip("Live value. Auto-initialised from Total Cost in Awake.")]
        [SerializeField] private int remainingCost = 250;

        [Tooltip("Cash taken per tick.")]
        [SerializeField] private int moneyPerTick = 10;

        [Tooltip("Seconds between each tick. 0.05 = 20 payments/sec.")]
        [SerializeField] private float depositInterval = 0.05f;

        [Header("World Text")]
        [Tooltip("World-space title text placed on the pad.")]
        [SerializeField] private TextMeshPro titleText;

        [Tooltip("World-space cost text placed on the pad.")]
        [SerializeField] private TextMeshPro costText;

        [Tooltip("Legacy 3D TextMesh cost object (optional). If assigned, this will be used instead of creating a new TextMeshPro.")]
        [SerializeField] private TextMesh legacyText;

        [Tooltip("Offset for the title text relative to the pad.")]
        [SerializeField] private Vector3 titleTextOffset = new Vector3(0f, 0.02f, 0.08f);

        [Tooltip("Offset for the cost text relative to the pad.")]
        [SerializeField] private Vector3 costTextOffset = new Vector3(0f, 0.02f, -0.08f);

        [Tooltip("Base color used for the floor text.")]
        [SerializeField] private Color floorTextColor = Color.white;

        [Tooltip("Outline color for the floor text.")]
        [SerializeField] private Color floorTextOutlineColor = Color.black;

        [Tooltip("Outline width for the floor text.")]
        [SerializeField] private float floorTextOutlineWidth = 0.2f;

        [Tooltip("Underlay offset for the floor text.")]
        [SerializeField] private float floorTextUnderlayOffset = 0.02f;

        [Tooltip("Font size for the floor text.")]
        [SerializeField] private float floorTextFontSize = 3.2f;

        [Header("Money Icon")]
        [Tooltip("Optional icon that bounces on each deposit.")]
        [SerializeField] private Transform moneyIcon;

        [Tooltip("Bounce height for the money icon on each deposit.")]
        [SerializeField] private float moneyIconBounceHeight = 0.12f;

        [Tooltip("Bounce duration for the money icon on each deposit.")]
        [SerializeField] private float moneyIconBounceDuration = 0.18f;

        [Tooltip("Rotation amount applied while the money icon bounces.")]
        [SerializeField] private float moneyIconRotateAmount = 18f;

        [Header("Effects")]
        [SerializeField] private ParticleSystem unlockParticle;
        [SerializeField] private ParticleSystem confettiParticle;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip unlockSound;

        [Tooltip("Renderers that should glow (emission boost) while depositing.")]
        [SerializeField] private Renderer[] glowRenderers;

        [Tooltip("Color the glow renderers lerp toward while depositing.")]
        [SerializeField] private Color glowColor = new Color(0.2f, 1f, 0.4f);

        [Header("Animation")]
        [Tooltip("Scale duration of the target object's reveal.")]
        [SerializeField] private float targetRevealDuration = 0.4f;

        [Tooltip("Delay before the target object is revealed after unlock.")]
        [SerializeField] private float unlockDelay = 1f;

        [Tooltip("How far the cost text pops on every deposit (local scale multiplier).")]
        [SerializeField] private float costPopScale = 1.2f;

        [Tooltip("How long the cost pop animation lasts.")]
        [SerializeField] private float costPopDuration = 0.09f;

        [Tooltip("How far the cost text moves upward during the pop.")]
        [SerializeField] private float costPopHeight = 0.04f;

        [Header("Debug")]
        [Tooltip("If empty, falls back to EconomyManager.Instance.")]
        [SerializeField] private MonoBehaviour moneyManagerOverride;

        [Tooltip("Player Transform. If empty, auto-found by Player tag on first enter.")]
        [SerializeField] private Transform player;

        [Tooltip("Money prefab that flies from player to pad.")]
        [SerializeField] private GameObject moneyPrefab;

        [Tooltip("Draw the trigger and target gizmos in the scene view.")]
        [SerializeField] private bool showGizmos = true;

        private Collider _trigger;
        private Coroutine _depositCo;
        private Coroutine _glowCo;
        private Coroutine _popCo;
        private Coroutine _moneyIconCo;
        private bool _unlocked;
        private bool _depositing;
        private bool _unlockSequenceStarted;
        private Vector3 _costTextBaseScale;
        private Vector3 _costTextBasePosition;
        private Vector3 _moneyIconBasePosition;
        private Quaternion _moneyIconBaseRotation;
        private string _displayedTitle;
        private string _displayedCostText;
        private WaitForSeconds _depositWait;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private MaterialPropertyBlock _mpb;
        private object _floatingTextPoolInstance;
        private MethodInfo _showFloatingMethod;

        public bool IsUnlocked => _unlocked;
        public int RemainingCost => remainingCost;

        private void Awake()
        {
            _trigger = GetComponent<Collider>();
            if (_trigger != null)
                _trigger.isTrigger = true;

            if (remainingCost <= 0 || remainingCost > totalCost)
                remainingCost = totalCost;

            _mpb = new MaterialPropertyBlock();
            CacheGlowState();
            EnsureWorldTextSetup();
            ValidateWorldTextOnly();
            ResolveFloatingTextPool();

            Transform activeCostTextTransform = GetActiveCostTextTransform();
            if (activeCostTextTransform != null)
            {
                _costTextBaseScale = activeCostTextTransform.localScale;
                _costTextBasePosition = activeCostTextTransform.localPosition;
            }

            if (moneyIcon != null)
            {
                _moneyIconBasePosition = moneyIcon.localPosition;
                _moneyIconBaseRotation = moneyIcon.localRotation;
            }

            _depositWait = new WaitForSeconds(Mathf.Max(0.01f, depositInterval));
            RefreshFloorText(true);
            if (_unlocked)
                SetVisible(false);
        }

        private void Start()
        {
            RefreshFloorText(true);
        }

        private void Reset()
        {
            Collider c = GetComponent<Collider>();
            if (c == null) c = gameObject.AddComponent<BoxCollider>();
            c.isTrigger = true;
        }

        private void OnDisable()
        {
            StopDepositImmediately();
            StopGlow();
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                Gizmos.color = new Color(0f, 1f, 0f, 0.18f);
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            }

            Vector3 moneyTarget = GetMoneyFlyTargetPosition();
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(moneyTarget, 0.15f);
            Gizmos.DrawLine(transform.position + Vector3.up * 0.2f, moneyTarget);

            if (titleText != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(titleText.transform.position, 0.03f);
            }

            if (costText != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawWireSphere(costText.transform.position, 0.03f);
            }

            if (legacyText != null)
            {
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(legacyText.transform.position, 0.03f);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_unlocked) return;
            if (!other.CompareTag("Player")) return;

            if (player == null)
                player = other.transform;

            if (_depositing) return;

            _depositCo = StartCoroutine(DepositLoop());
        }

        private void OnTriggerExit(Collider other)
        {
            if (!other.CompareTag("Player")) return;
            StopDepositImmediately();
        }

        private IEnumerator DepositLoop()
        {
            _depositing = true;
            StartGlow();

            while (_depositing && !_unlocked)
            {
                if (player == null || !player.gameObject.activeInHierarchy)
                    break;

                EconomyManager economy = ResolveEconomy();
                if (economy == null)
                {
                    yield return _depositWait;
                    continue;
                }

                if (economy.currentCash <= 0 || remainingCost <= 0)
                {
                    if (remainingCost <= 0)
                        break;
                    yield return _depositWait;
                    continue;
                }

                int depositAmount = Mathf.Min(moneyPerTick, remainingCost, economy.currentCash);
                if (depositAmount <= 0)
                {
                    yield return _depositWait;
                    continue;
                }

                economy.SpendCash(depositAmount);
                remainingCost -= depositAmount;
                if (remainingCost < 0) remainingCost = 0;

                RefreshFloorText(false);
                PopCostText();
                BounceMoneyIcon();
                ShowOptionalFloatingText(transform.position + Vector3.up * 1.5f, depositAmount.ToString(), Color.green, 0.7f, 0.9f);

                if (moneyPrefab != null)
                    SpawnFlyingMoney();

                if (remainingCost <= 0)
                    break;

                yield return _depositWait;
            }

            _depositing = false;
            StopGlow();

            if (remainingCost <= 0 && !_unlocked)
                StartCoroutine(UnlockSequence());
        }

        private void StopDepositImmediately()
        {
            if (_depositCo != null)
            {
                StopCoroutine(_depositCo);
                _depositCo = null;
            }
            _depositing = false;
            StopGlow();
        }

        private void StartGlow()
        {
            if (glowRenderers == null || glowRenderers.Length == 0) return;
            StopGlow();
            _glowCo = StartCoroutine(GlowRoutine(true));
        }

        private void StopGlow()
        {
            if (_glowCo != null)
            {
                StopCoroutine(_glowCo);
                _glowCo = null;
            }
            if (glowRenderers == null) return;

            for (int i = 0; i < glowRenderers.Length; i++)
            {
                if (glowRenderers[i] == null) continue;
                glowRenderers[i].GetPropertyBlock(_mpb);
                _mpb.SetColor(EmissionColorId, Color.black);
                glowRenderers[i].SetPropertyBlock(_mpb);
            }
        }

        private IEnumerator GlowRoutine(bool on)
        {
            float t = 0f;
            Color start = Color.black;
            Color end = on ? glowColor : Color.black;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.15f;
                Color c = Color.Lerp(start, end, t);
                for (int i = 0; i < glowRenderers.Length; i++)
                {
                    if (glowRenderers[i] == null) continue;
                    glowRenderers[i].GetPropertyBlock(_mpb);
                    _mpb.SetColor(EmissionColorId, c);
                    glowRenderers[i].SetPropertyBlock(_mpb);
                }
                yield return null;
            }
        }

        private void PopCostText()
        {
            Transform costTransform = GetActiveCostTextTransform();
            if (costTransform == null) return;
            if (_popCo != null)
                StopCoroutine(_popCo);
            _popCo = StartCoroutine(PopRoutine());
        }

        private IEnumerator PopRoutine()
        {
            Transform t = GetActiveCostTextTransform();
            if (t == null) yield break;

            if (_costTextBaseScale.sqrMagnitude < 0.0001f)
                _costTextBaseScale = t.localScale;

            Vector3 originalScale = _costTextBaseScale;
            Vector3 originalPosition = _costTextBasePosition;
            if (t.localPosition != originalPosition)
                t.localPosition = originalPosition;

            float duration = Mathf.Max(0.01f, costPopDuration);
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);
                float peak = k < 0.5f
                    ? Mathf.Lerp(1f, costPopScale, k * 2f)
                    : Mathf.Lerp(costPopScale, 1f, (k - 0.5f) * 2f);
                float offset = Mathf.Sin(k * Mathf.PI) * costPopHeight;
                t.localScale = originalScale * peak;
                t.localPosition = originalPosition + Vector3.up * offset;
                yield return null;
            }

            t.localScale = originalScale;
            t.localPosition = originalPosition;
            _popCo = null;
        }

        private void BounceMoneyIcon()
        {
            if (moneyIcon == null) return;
            if (_moneyIconCo != null)
                StopCoroutine(_moneyIconCo);
            _moneyIconCo = StartCoroutine(MoneyIconBounceRoutine());
        }

        private IEnumerator MoneyIconBounceRoutine()
        {
            Transform icon = moneyIcon;
            if (icon == null) yield break;

            Vector3 startPosition = _moneyIconBasePosition;
            Quaternion startRotation = _moneyIconBaseRotation;
            float duration = Mathf.Max(0.01f, moneyIconBounceDuration);
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);
                float bounce = Mathf.Sin(k * Mathf.PI) * moneyIconBounceHeight;
                float rotate = Mathf.Sin(k * Mathf.PI) * moneyIconRotateAmount;
                icon.localPosition = startPosition + Vector3.up * bounce;
                icon.localRotation = startRotation * Quaternion.Euler(0f, 0f, rotate);
                yield return null;
            }

            icon.localPosition = startPosition;
            icon.localRotation = startRotation;
            _moneyIconCo = null;
        }

        private void SpawnFlyingMoney()
        {
            if (player == null || moneyPrefab == null) return;

            Vector3 start = player.position + Vector3.up * 1.2f;
            GameObject bill = Instantiate(moneyPrefab, start, Quaternion.identity);

            UnlockMoney fly = bill.GetComponent<UnlockMoney>();
            if (fly == null)
                fly = bill.AddComponent<UnlockMoney>();

            Vector3 target = GetMoneyFlyTargetPosition();
            fly.Fly(start, target);
        }

        private IEnumerator UnlockSequence()
        {
            if (_unlocked || _unlockSequenceStarted) yield break;
            _unlockSequenceStarted = true;
            _unlocked = true;
            StopDepositImmediately();

            if (unlockParticle != null) unlockParticle.Play();
            if (confettiParticle != null) confettiParticle.Play();
            if (audioSource != null && unlockSound != null)
                audioSource.PlayOneShot(unlockSound);
            else if (unlockSound != null)
                AudioSource.PlayClipAtPoint(unlockSound, transform.position);

            if (titleText != null)
            {
                titleText.text = "UNLOCKED";
                titleText.color = Color.green;
            }

            ShowOptionalFloatingText(transform.position + Vector3.up * 2.5f, "UNLOCKED!", Color.yellow, 1f, 1.6f);

            if (targetObject != null)
            {
                targetObject.SetActive(true);
                if (unlockDelay > 0f)
                    yield return new WaitForSeconds(unlockDelay);
            }

            DetachParticles();

            SaveManager.SavePadUnlocked(padId, true);
            SaveManager.SaveProgress(padId);

            if (UnlockSequenceManager.Instance != null)
                UnlockSequenceManager.Instance.OnPadUnlocked(this);

            if (destroyPadOnUnlock)
                Destroy(gameObject);
            else
                gameObject.SetActive(false);
        }

        private void DetachParticles()
        {
            ParticleSystem[] parts = GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < parts.Length; i++)
            {
                ParticleSystem ps = parts[i];
                if (!ps.isPlaying) continue;
                Transform psT = ps.transform;
                psT.SetParent(null, true);
                Destroy(psT.gameObject, Mathf.Max(ps.main.duration, 2f));
            }
        }

        private static IEnumerator ScaleRoutine(Transform t, float from, float to, float duration)
        {
            if (t == null) yield break;
            duration = Mathf.Max(0.01f, duration);
            float time = 0f;
            while (time < duration)
            {
                time += Time.deltaTime;
                float k = Mathf.Clamp01(time / duration);
                float s = Mathf.LerpUnclamped(from, to, EaseOutBack(k));
                t.localScale = Vector3.one * s;
                yield return null;
            }
            t.localScale = Vector3.one * to;
        }

        private EconomyManager ResolveEconomy()
        {
            if (moneyManagerOverride is EconomyManager em && em != null)
                return em;
            if (EconomyManager.Instance != null)
                return EconomyManager.Instance;
            return FindObjectOfType<EconomyManager>();
        }

        private void RefreshFloorText(bool force = false)
        {
            if (titleText != null)
            {
                string nextTitle = _unlocked ? "UNLOCKED" : title.ToUpperInvariant();
                if (force || _displayedTitle != nextTitle)
                {
                    titleText.text = nextTitle;
                    titleText.color = _unlocked ? Color.green : floorTextColor;
                    _displayedTitle = nextTitle;
                }
            }

            string nextCost = remainingCost.ToString();
            if (force || _displayedCostText != nextCost)
            {
                UpdateCostText(remainingCost);
                _displayedCostText = nextCost;
            }
        }

        private void EnsureWorldTextSetup()
        {
            // Resolve any existing cost/title text references (try to reuse children first)
            ResolveCostTextReferences();

            if (titleText == null)
                titleText = GetOrCreateTextMesh("Title", titleTextOffset);

            if (costText == null && legacyText == null)
                costText = GetOrCreateTextMesh("Cost", costTextOffset);

            if (moneyIcon == null)
                moneyIcon = GetOrCreateMoneyIcon();

            if (titleText != null)
            {
                titleText.transform.SetParent(transform, false);
                titleText.transform.localPosition = titleTextOffset;
                titleText.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                titleText.text = title.ToUpperInvariant();
                titleText.alignment = TextAlignmentOptions.Center;
                titleText.enableWordWrapping = false;
                titleText.raycastTarget = false;
                titleText.richText = false;
                titleText.color = floorTextColor;
                titleText.fontStyle = FontStyles.Bold;
                ConfigureTextMeshMaterial(titleText);
            }

            if (costText != null)
            {
                costText.transform.SetParent(transform, false);
                costText.transform.localPosition = costTextOffset;
                costText.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                costText.alignment = TextAlignmentOptions.Center;
                costText.enableWordWrapping = false;
                costText.raycastTarget = false;
                costText.richText = false;
                costText.color = floorTextColor;
                costText.fontStyle = FontStyles.Bold;
                ConfigureTextMeshMaterial(costText);
            }

            // If a legacy TextMesh is present and no TextMeshPro was used, configure it for display
            if (costText == null && legacyText != null)
            {
                legacyText.transform.SetParent(transform, false);
                legacyText.transform.localPosition = costTextOffset;
                legacyText.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                if (legacyText.transform.localScale.sqrMagnitude < 0.0001f)
                    legacyText.transform.localScale = Vector3.one * 0.1f;
                legacyText.anchor = TextAnchor.MiddleCenter;
                legacyText.alignment = TextAlignment.Center;
                legacyText.color = floorTextColor;
                if (legacyText.fontSize <= 0)
                    legacyText.fontSize = Mathf.RoundToInt(floorTextFontSize * 10f);
            }

            if (moneyIcon != null)
            {
                moneyIcon.SetParent(transform, false);
                moneyIcon.localPosition = Vector3.zero;
                moneyIcon.localRotation = Quaternion.identity;
                moneyIcon.localScale = Vector3.one * 0.18f;
            }
        }

        private TextMeshPro GetOrCreateTextMesh(string name, Vector3 localPosition)
        {
            Transform existing = transform.Find(name);
            if (existing != null)
            {
                TextMeshPro found = existing.GetComponent<TextMeshPro>();
                if (found != null) return found;

                TextMesh foundLegacy = existing.GetComponent<TextMesh>();
                if (foundLegacy != null)
                {
                    legacyText = foundLegacy;
                    return null;
                }
            }

            GameObject textObject = new GameObject(name, typeof(TextMeshPro));
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = localPosition;
            textObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            textObject.transform.localScale = Vector3.one * 0.1f;
            textObject.layer = gameObject.layer;
            TextMeshPro textMesh = textObject.GetComponent<TextMeshPro>();
            EnsureTextMeshProFont(textMesh);
            return textMesh;
        }

        private TextMeshPro GetOrCreateTextMeshFromObject(GameObject sourceObject, Vector3 localPosition)
        {
            if (sourceObject == null)
                return null;

            TextMeshPro existingTmp = sourceObject.GetComponent<TextMeshPro>();
            if (existingTmp != null)
                return existingTmp;

            TextMesh foundLegacy = sourceObject.GetComponent<TextMesh>();
            if (foundLegacy != null)
            {
                legacyText = foundLegacy;
                return null;
            }

            return AddTextMeshProToExisting(sourceObject, localPosition);
        }

        private void ResolveCostTextReferences()
        {
            // If an explicit legacy TextMesh was assigned in the inspector, prefer it
            if (legacyText != null)
            {
                return;
            }
            // Prefer explicit TextMeshPro references
            if (costText == null)
            {
                // look for a child named Cost or New Text
                Transform costChild = transform.Find("Cost") ?? transform.Find("New Text");
                if (costChild != null)
                {
                    TextMeshPro tmp = costChild.GetComponent<TextMeshPro>();
                    if (tmp != null)
                        costText = tmp;
                    else
                    {
                        // keep legacy TextMesh if present and use it as the displayed cost
                        TextMesh legacy = costChild.GetComponent<TextMesh>();
                        if (legacy != null)
                        {
                            legacyText = legacy;
                        }
                    }
                }
            }

            // Fallback: search children for any TextMeshPro
            if (costText == null)
                costText = GetComponentInChildren<TextMeshPro>(true);

            if (titleText == null)
                titleText = GetComponentInChildren<TextMeshPro>(true);
        }

        private void UpdateCostText(int value)
        {
            string textValue = value.ToString();
            if (costText != null)
                costText.text = textValue;
            if (legacyText != null)
                legacyText.text = textValue;
        }

        private Transform GetActiveCostTextTransform()
        {
            if (costText != null)
                return costText.transform;
            if (legacyText != null)
                return legacyText.transform;
            if (titleText != null)
                return titleText.transform;
            return null;
        }

        private bool IsPlayerCollider(Collider other)
        {
            if (other == null) return false;
            if (other.CompareTag("Player")) return true;
            if (other.transform.root != null && other.transform.root.CompareTag("Player")) return true;
            return other.GetComponentInParent<CharacterController>() != null || other.GetComponentInParent<PlayerController>() != null;
        }

        private void AssignPlayerFromCollider(Collider other)
        {
            if (player != null || other == null) return;
            if (other.transform.root != null && other.transform.root.CompareTag("Player"))
                player = other.transform.root;
            else if (other.CompareTag("Player"))
                player = other.transform;
            else
                player = other.GetComponentInParent<PlayerController>()?.transform ?? other.GetComponentInParent<CharacterController>()?.transform;
        }

        private void OnTriggerStay(Collider other)
        {
            if (_unlocked) return;
            if (!IsPlayerCollider(other)) return;

            AssignPlayerFromCollider(other);

            if (_depositing) return;

            _depositCo = StartCoroutine(DepositLoop());
        }

        private TextMeshPro GetOrCreateTextMeshFromExistingLegacy(string childName, Vector3 localPosition)
        {
            Transform existing = transform.Find(childName);
            if (existing == null)
                return null;

            TextMeshPro existingTmp = existing.GetComponent<TextMeshPro>();
            if (existingTmp != null)
                return existingTmp;

            TextMesh legacyText = existing.GetComponent<TextMesh>();
            if (legacyText == null)
                return null;

            DestroyImmediate(legacyText);
            existing.name = "Cost";
            return AddTextMeshProToExisting(existing.gameObject, localPosition);
        }

        private TextMeshPro AddTextMeshProToExisting(GameObject existingObject, Vector3 localPosition)
        {
            TextMeshPro tmp = existingObject.AddComponent<TextMeshPro>();
            existingObject.transform.SetParent(transform, false);
            existingObject.transform.localPosition = localPosition;
            existingObject.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            existingObject.transform.localScale = Vector3.one * 0.1f;
            existingObject.layer = gameObject.layer;
            EnsureTextMeshProFont(tmp);
            return tmp;
        }

        private void ValidateWorldTextOnly()
        {
            // Warn if any TextMeshProUGUI components exist under this pad
            Component[] components = GetComponentsInChildren<Component>(true);
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] != null && components[i].GetType().Name == "TextMeshProUGUI")
                    Debug.LogWarning("[UnlockPad] Found a TextMeshProUGUI under the pad. Use a 3D TextMeshPro instead.", components[i]);
            }
        }

        private void EnsureTextMeshProFont(TextMeshPro textMesh)
        {
             if (textMesh == null) return;
            if (textMesh.font == null)
                textMesh.font = TMP_Settings.defaultFontAsset;
            if (textMesh.fontSharedMaterial == null && textMesh.font != null)
                textMesh.fontSharedMaterial = textMesh.font.material;
        }

        private Transform GetOrCreateMoneyIcon()
        {
            Transform existing = transform.Find("MoneyIcon");
            if (existing != null) return existing;

            GameObject iconObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            iconObject.name = "MoneyIcon";
            iconObject.transform.SetParent(transform, false);
            iconObject.transform.localPosition = Vector3.zero;
            iconObject.transform.localRotation = Quaternion.identity;
            iconObject.transform.localScale = Vector3.one * 0.18f;
            iconObject.layer = gameObject.layer;
            Destroy(iconObject.GetComponent<BoxCollider>());
            return iconObject.transform;
        }

        private void ConfigureTextMeshMaterial(TextMeshPro textMesh)
        {
            if (textMesh == null) return;
            Material baseMaterial = textMesh.fontSharedMaterial != null ? textMesh.fontSharedMaterial : null;
            Material material = baseMaterial != null ? new Material(baseMaterial) : new Material(Shader.Find("TextMeshPro/Distance Field"));
            if (material == null) return;
            textMesh.fontSharedMaterial = material;
            textMesh.fontMaterial = material;
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, floorTextOutlineWidth);
            material.SetColor(ShaderUtilities.ID_OutlineColor, floorTextOutlineColor);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, floorTextUnderlayOffset);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -floorTextUnderlayOffset);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, Color.black);
            material.EnableKeyword("UNDERLAY_ON");
        }

        private void ResolveFloatingTextPool()
        {
            if (_floatingTextPoolInstance != null && _showFloatingMethod != null)
                return;

            try
            {
                foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    foreach (Type type in assembly.GetTypes())
                    {
                        if (type.Name != "FloatingTextPool") continue;
                        PropertyInfo instanceProperty = type.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static);
                        if (instanceProperty == null) continue;
                        _floatingTextPoolInstance = instanceProperty.GetValue(null);
                        _showFloatingMethod = type.GetMethod("ShowFloating", new[] { typeof(Vector3), typeof(string), typeof(Color), typeof(float), typeof(float) });
                        return;
                    }
                }
            }
            catch (Exception)
            {
                _floatingTextPoolInstance = null;
                _showFloatingMethod = null;
            }
        }

        private void ShowOptionalFloatingText(Vector3 worldPos, string message, Color color, float duration, float scale)
        {
            if (_showFloatingMethod == null || _floatingTextPoolInstance == null) return;
            try
            {
                _showFloatingMethod.Invoke(_floatingTextPoolInstance, new object[] { worldPos, message, color, duration, scale });
            }
            catch (Exception)
            {
            }
        }

        private Vector3 GetMoneyFlyTargetPosition()
        {
            return transform.position + Vector3.up * 0.5f;
        }

        private void CacheGlowState()
        {
            if (glowRenderers == null || glowRenderers.Length == 0) return;
            for (int i = 0; i < glowRenderers.Length; i++)
            {
                Renderer r = glowRenderers[i];
                if (r == null) continue;
                Material[] mats = r.materials;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] != null && mats[m].HasProperty(EmissionColorId))
                        mats[m].EnableKeyword("_EMISSION");
                }
            }
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        public void SetRemainingCost(int value)
        {
            remainingCost = Mathf.Clamp(value, 0, totalCost);
            RefreshFloorText(true);
            if (remainingCost <= 0 && !_unlocked && !_unlockSequenceStarted)
                StartCoroutine(UnlockSequence());
        }

        public void ResetCost()
        {
            if (_unlocked) return;
            remainingCost = totalCost;
            RefreshFloorText(true);
        }

        public void UnlockInstantly()
        {
            if (_unlocked) return;
            SetRemainingCost(0);
        }

        public int GetPadId()
        {
            return padId;
        }

        public void SetUnlockedState(bool unlocked)
        {
            _unlocked = unlocked;
            if (unlocked)
            {
                remainingCost = 0;
                RefreshFloorText(true);
                SetVisible(false);
            }
            else
            {
                remainingCost = Mathf.Clamp(remainingCost, 0, totalCost);
                RefreshFloorText(true);
            }
        }

        public void SetVisible(bool visible)
        {
            if (gameObject.activeSelf != visible)
                gameObject.SetActive(visible);
        }
    }
}
