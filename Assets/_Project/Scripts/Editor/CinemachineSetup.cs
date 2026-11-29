using SlimeHunter.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEngine;

namespace SlimeHunter.EditorTools
{
    /// <summary>
    /// Câmera do jogador via Cinemachine: CinemachineBrain na Camera real e uma CinemachineCamera
    /// (com Impulse Listener) filha do CameraPivot. O PlayerLook continua girando o pivô; a câmera virtual
    /// só herda a pose, e o Brain copia para a Camera (onde as cutscenes podem entrar com prioridade maior).
    /// Menu: Slime Hunter > Camera > Aplicar Cinemachine no Player
    /// </summary>
    public static class CinemachineSetup
    {
        public const int PlayerPriority = 10;

        [MenuItem("Slime Hunter/Camera/Aplicar Cinemachine no Player")]
        public static void ApplyToPlayerPrefab()
        {
            string path = PlayerSetup.PrefabDir + "/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                Setup(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            Debug.Log("[CinemachineSetup] Player.prefab atualizado com CinemachineBrain + PlayerVCam.");
        }

        /// <summary>Idempotente: pode rodar de novo sem duplicar nada.</summary>
        public static void Setup(GameObject root)
        {
            var cam = root.GetComponentInChildren<Camera>(true);
            var look = root.GetComponent<PlayerLook>();
            if (cam == null || look == null) { Debug.LogError("[CinemachineSetup] Player sem Camera/PlayerLook."); return; }
            Transform pivot = cam.transform.parent;

            var brain = cam.GetComponent<CinemachineBrain>();
            if (brain == null) brain = cam.gameObject.AddComponent<CinemachineBrain>();
            brain.DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 0.8f);

            var vcam = root.GetComponentInChildren<CinemachineCamera>(true);
            if (vcam == null)
            {
                var go = new GameObject("PlayerVCam");
                go.transform.SetParent(pivot, false);
                vcam = go.AddComponent<CinemachineCamera>();
            }
            vcam.transform.SetParent(pivot, false);
            vcam.transform.localPosition = cam.transform.localPosition;
            vcam.transform.localRotation = cam.transform.localRotation;
            vcam.Priority = PlayerPriority;

            var lens = vcam.Lens;
            lens.FieldOfView = cam.fieldOfView;
            lens.NearClipPlane = cam.nearClipPlane;
            lens.FarClipPlane = cam.farClipPlane;
            vcam.Lens = lens;

            var listener = vcam.GetComponent<CinemachineImpulseListener>();
            if (listener == null) listener = vcam.gameObject.AddComponent<CinemachineImpulseListener>();
            listener.ChannelMask = 1;
            listener.Gain = 0.25f;             // primeira pessoa: tremida forte enjoa; as forças do jogo são relativas a isso
            listener.UseCameraSpace = false;   // as forças vêm em direções do mundo (para baixo, direção do golpe)
            listener.Use2DDistance = false;

            PlayerSetup.SetRef(look, "virtualCamera", vcam);
            if (root.GetComponent<PlayerCameraFx>() == null) root.AddComponent<PlayerCameraFx>();
        }
    }
}
