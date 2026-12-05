using MalbersAnimations.HAP;
using UnityEngine;

namespace KopliSoft.Dialogue
{
    /// <summary>
    /// Sets a boolean ink variable to true when somebody mounts this animal (Malbers Mountable), so dialogue can react
    /// to "has ridden it". The variable is part of the ink state and is saved with it.
    /// </summary>
    public class InkMountFlag : MonoBehaviour
    {
        [Tooltip("Boolean ink variable set to true on mounting (declared with VAR in the chapter's ink)")]
        [SerializeField]
        private string variable;

        private Mountable mountable;

        void Awake()
        {
            mountable = GetComponentInChildren<Mountable>(true);
            if (mountable == null)
            {
                Debug.LogWarning("InkMountFlag on '" + name + "' found no Mountable", this);
                return;
            }
            mountable.OnMounted.AddListener(OnMounted);
        }

        void OnDestroy()
        {
            if (mountable != null)
            {
                mountable.OnMounted.RemoveListener(OnMounted);
            }
        }

        private void OnMounted()
        {
            var manager = InvestigationManager.Instance;
            if (manager == null)
            {
                Debug.LogWarning("InkMountFlag: no InvestigationManager in the scene", this);
                return;
            }
            if (!manager.Story.variablesState.GlobalVariableExistsWithName(variable))
            {
                Debug.LogWarning("InkMountFlag: the ink story has no variable '" + variable + "'", this);
                return;
            }
            manager.Story.variablesState[variable] = true;
        }
    }
}
