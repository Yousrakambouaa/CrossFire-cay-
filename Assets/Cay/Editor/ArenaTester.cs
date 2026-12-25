using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cay
{
    public sealed class ArenaTester : EditorWindow
    {
        const string Pending = "Cay.ArenaTester.Pending";
        const string Testing = "Cay.ArenaTester.Active";
        [SerializeField] int arena, slot;

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged += OnModeChanged;
            EditorApplication.delayCall += RestoreSandbox;
        }

        static void RestoreSandbox()
        {
            // Profile.sandbox is nonserialized. Restore it after script reloads.
            if (EditorApplication.isPlaying && SessionState.GetBool(Testing, false))
            {
                var game = FindFirstObjectByType<CayGame>();
                if (game && game.p != null) game.p.sandbox = true;
            }
        }

        [MenuItem("Tools/Crossfire Cay/Arena Tester")]
        [MenuItem("Cay/Arena Tester")]
        static void Open()
        {
            GetWindow<ArenaTester>("Arena Tester").minSize = new Vector2(330, 155);
        }

        void OnGUI()
        {
            var game = FindFirstObjectByType<CayGame>();
            if (!game || !game.book)
            {
                EditorGUILayout.HelpBox("Open the Crossfire Cay scene to test a contract.", MessageType.Info);
                using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
                    if (GUILayout.Button("Open Crossfire Cay") && EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                        EditorSceneManager.OpenScene("Assets/Cay/Crossfire Cay.unity");
                return;
            }

            EditorGUILayout.Space();
            int selected = EditorGUILayout.Popup("Arena", arena, CayBook.Arenas);
            if (selected != arena) { arena = selected; slot = 0; }
            var missions = game.book.missions;
            var ids = Enumerable.Range(0, missions.Length).Where(i => CayBook.Arena(i) == arena).ToArray();
            if (ids.Length == 0) return;
            slot = EditorGUILayout.Popup("Contract", Mathf.Clamp(slot, 0, ids.Length - 1),
                ids.Select(i => $"{i + 1:00}   {missions[i].title}").ToArray());
            EditorGUILayout.HelpBox("Test with your current loadout. Progress and rewards are temporary until you stop Play Mode.", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorApplication.isCompiling ||
                       EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Play", GUILayout.Height(30))) Play(ids[slot]);
        }

        static void Play(int index)
        {
            if (!EditorApplication.isPlaying)
            {
                SessionState.SetInt(Pending, index);
                EditorApplication.EnterPlaymode();
                return;
            }

            var game = FindFirstObjectByType<CayGame>();
            if (!game || game.p == null || index < 0 || index >= game.book.missions.Length)
            {
                Debug.LogError("Arena Tester could not find the selected contract in the running scene.");
                return;
            }
            SessionState.SetBool(Testing, true);
            game.p.sandbox = true;
            game.mission = index;
            game.StartBattle();
            EditorApplication.isPaused = false;
        }

        static void OnModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                int index = SessionState.GetInt(Pending, -1);
                SessionState.EraseInt(Pending);
                if (index >= 0) Play(index);
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseInt(Pending);
                SessionState.EraseBool(Testing);
            }
        }
    }
}
