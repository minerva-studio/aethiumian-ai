using Aethiumian.AI.Variables;
using UnityEngine;

namespace Aethiumian.AI
{
    /// <summary>
    /// Driver of Behaviour tree 
    /// </summary>
    public class AI : MonoBehaviour
    {
        /// <summary>
        /// Serialized property name for the behaviour tree data asset.
        /// </summary>
        public const string DataFieldName = nameof(data);

        [SerializeField]
        private MonoBehaviour controlTarget;
        [SerializeField]
        private BehaviourTreeData data;
        [System.NonSerialized]
        private BehaviourTree behaviourTree;

        [Tooltip("Set AI start when enter scene")]
        public bool awakeStart = true;
        [Tooltip("Set AI auto restart")]
        public bool autoRestart = true;

        /// <summary>Gets or sets whether each behaviour-tree stack advances at most one node step per frame.</summary>
        public bool SingleNodeStepPerTick { get; set; }

        /// <summary>
        /// This is the final state of whether AI will auto restarts
        /// </summary>
        private bool _autoRestart = false;


        /// <summary>
        /// Runtime-only pause state owned by this AI driver.
        /// </summary>
        public bool IsPaused { get; private set; }

        /// <summary>
        /// Prevents Unity Start from issuing a deferred start after End(false)
        /// was called before the behaviour tree was created.
        /// </summary>
        private bool _startBlocked;


        public bool IsRunning => behaviourTree?.IsRunning == true;

        public BehaviourTreeData Data { get => data; internal set { data = value; this.enabled = value != null; } }
        public BehaviourTree BehaviourTree { get => behaviourTree; }
        public MonoBehaviour ControlTarget { get => controlTarget; set => controlTarget = value; }


#if UNITY_EDITOR
        public void OnValidate()
        {
            try
            {
                if (Data == null) return;
                if (Data.targetScript != null)
                {
                    controlTarget = GetComponent(Data.targetScript.GetClass()) as MonoBehaviour;
                }
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                Debug.LogError("Cannot found target script " + Data.targetScript.GetClass() + " on the same GameObject!");
                throw;
            }
        }
#endif
        private void Awake()
        {
            if (!Data) enabled = false;
        }

        void Start()
        {
            // An explicit start or reload can already have installed the runtime tree.
            if (behaviourTree != null) return;

            CreateBehaviourTree();
            if (!_startBlocked && awakeStart) Start(autoRestart);
            else { _autoRestart = false; }
        }

        void Update()
        {
            if (IsPaused || behaviourTree == null) return;
            if (!behaviourTree.IsRunning) return;
            behaviourTree.Update();
        }

        void LateUpdate()
        {
            if (IsPaused || behaviourTree == null) return;
            if (!behaviourTree.IsRunning) return;
            behaviourTree.LateUpdate();
        }

        void FixedUpdate()
        {
            if (IsPaused || behaviourTree == null) return;
            if (behaviourTree.IsInitialized && !behaviourTree.IsRunning && _autoRestart) behaviourTree.Start();
            if (!behaviourTree.IsRunning) return;
            behaviourTree.FixedUpdate();
        }

        private void OnDestroy()
        {
            behaviourTree?.End();
        }

        private void OnEnable()
        {
            if (!IsPaused) behaviourTree?.RefreshTimerState();
        }

        private void OnDisable()
        {
            behaviourTree?.RefreshTimerState();
        }

        void CreateBehaviourTree()
        {
            behaviourTree = new BehaviourTree(Data, gameObject, controlTarget);
        }

        [ContextMenu("Start Behaviour Tree")]
        public void StartBehaviourTree() => Start(autoRestart);

        /// <summary>Starts the configured tree once it is initialized, even before Unity calls Start.</summary>
        /// <param name="autoRestart">Whether the driver should restart the tree after it stops.</param>
#pragma warning disable UNT0006 
        public void Start(bool autoRestart)
#pragma warning restore UNT0006  
        {
            this._autoRestart = autoRestart;
            _startBlocked = false;
            if (!Data) return;
            if (behaviourTree == null) CreateBehaviourTree();
            behaviourTree.StartWhenInitialized();
        }

        /// <summary>
        /// Reload the entire behaviour tree
        /// </summary>
        [ContextMenu("Reload Behaviour Tree")]
        public void Reload()
        {
            if (behaviourTree == null) return;
            behaviourTree.End();
            CreateBehaviourTree();
            if (autoRestart) behaviourTree.StartWhenInitialized();
        }

        /// <summary>
        /// Reload the entire behaviour tree with given data
        /// </summary>
        public void Reload(BehaviourTreeData behaviourTreeData) => Reload(behaviourTreeData, autoRestart);

        /// <summary>
        /// Replaces the runtime tree, cancelling any queued start on the previous tree.
        /// </summary>
        /// <param name="behaviourTreeData">The new tree asset, or null to clear the tree and disable the driver.</param>
        /// <param name="autoRestart">Whether to start the new tree and restart it after it stops.</param>
        public void Reload(BehaviourTreeData behaviourTreeData, bool autoRestart)
        {
            behaviourTree?.End();
            behaviourTree = null;
            _autoRestart = false;
            this.Data = behaviourTreeData;
            this.autoRestart = autoRestart;
            if (behaviourTreeData == null) return;
            CreateBehaviourTree();
            if (autoRestart) Start(true);
        }

        public void Reload(bool autoRestart)
        {
            this._autoRestart = autoRestart;
            Reload();
        }



        [ContextMenu("Pause")]
        public void Pause()
        {
            IsPaused = true;
            behaviourTree?.RefreshTimerState();
        }

        [ContextMenu("Resume")]
        public void Resume()
        {
            IsPaused = false;
            behaviourTree?.RefreshTimerState();
        }

        [ContextMenu("End")]
        public void End()
        {
            if (behaviourTree == null) return;
            behaviourTree.End();
        }
        public void End(bool autoRestart)
        {
            this._autoRestart = autoRestart;
            _startBlocked = !autoRestart;
            behaviourTree?.End();
        }






        public void SetVariable(string name, object value)
        {
            behaviourTree?.SetVariable(name, value);
        }

        public void SetGlobalVariable(string name, object value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalVariable<T>(string name, T value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetVariable(string name, object value, bool isGlobal = false)
        {
            if (isGlobal)
            {
                SetGlobalVariable(name, value);
            }
            else
            {
                behaviourTree.SetVariable(name, value);
            }
        }

        public void SetVariable<T>(string name, T value, bool isGlobal = false)
        {
            if (isGlobal)
            {
                SetGlobalVariable(name, value);
            }
            else
            {
                if (behaviourTree.SetVariable(name, value) == false)
                    Debug.LogWarning(name + " does not exist");
            }
        }

        public void SetBool(string name, bool value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetFloat(string name, float value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetInt(string name, int value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetVector2(string name, Vector2 value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetVector3(string name, Vector3 value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetVector4(string name, Vector4 value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetColor(string name, Color value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetObject(string name, UnityEngine.Object value)
        {
            behaviourTree.SetVariable(name, value);
        }

        public void SetGlobalBool(string name, bool value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalFloat(string name, float value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalInt(string name, int value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalVector2(string name, Vector2 value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalVector3(string name, Vector3 value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalVector4(string name, Vector4 value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalColor(string name, Color value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void SetGlobalObject(string name, UnityEngine.Object value)
        {
            BehaviourTree.SetGlobalVariable(name, value);
        }

        public void AnimationEvent_SetVariable(AnimationEvent animationEvent)
        {
            string raw = animationEvent.stringParameter;
            var arr = raw.Split("=");
            string name = arr[0].StartsWith('#') ? arr[0][1..] : arr[0];
            string valueString = arr.Length <= 1 ? null : arr[1];

            object value = null;

            var type = behaviourTree.Variables.GetVariableType(name);
            if (!type.HasValue)
            {
                return;
            }
            var typeValue = type.Value;
            switch (typeValue)
            {
                case VariableType.String:
                    if (string.IsNullOrEmpty(valueString))
                    {
                        value = string.Empty;
                    }
                    break;
                case VariableType.Int:
                    value = animationEvent.intParameter;
                    break;
                case VariableType.Float:
                    value = animationEvent.floatParameter;
                    break;
                case VariableType.Bool:
                    value = animationEvent.intParameter != 0;
                    break;
                case VariableType.Vector2:
                    if (string.IsNullOrEmpty(valueString))
                        return;
                    if (!VectorUtility.TryParseVector2(valueString, out var val))
                        return;
                    else value = val;
                    break;
                case VariableType.Vector3:
                    if (string.IsNullOrEmpty(valueString))
                        return;
                    if (!VectorUtility.TryParseVector3(valueString, out var val3))
                        return;
                    else value = val3;
                    break;
                case VariableType.Vector4:
                    if (string.IsNullOrEmpty(valueString))
                        return;
                    if (!VectorUtility.TryParseVector4(valueString, out var val4))
                        return;
                    else value = val4;
                    break;
                case VariableType.UnityObject:
                    value = animationEvent.objectReferenceParameter;
                    break;
                case VariableType.Generic:
                    return;
                default:
                    break;
            }

            SetVariable(name, value, arr[0].StartsWith('#'));
        }
    }
}
