using DiviniumShardana.Dialogue;
using DiviniumShardana.Gameplay;
using UnityEngine;

namespace DiviniumShardana.Story
{
    // The tableau never moves the gameplay actor or its saved position.
    [DefaultExecutionOrder(100)]
    public sealed class ShelterTableau : MonoBehaviour
    {
        [SerializeField] private GameObject eveningSignal, actors, kaelo;
        [SerializeField] private Renderer playerVisual;
        [SerializeField] private ZoneCameraController rig;
        [SerializeField] private Camera cameraView;
        [SerializeField] private Vector3 cameraPosition, cameraLookAt;
        private bool showing, previousVisibility, previousRig;
        public void Configure(GameObject signal, GameObject group, GameObject lead, Renderer visual,
            ZoneCameraController cameraRig, Camera camera, Vector3 position, Vector3 lookAt)
        { eveningSignal = signal; actors = group; kaelo = lead; playerVisual = visual; rig = cameraRig;
            cameraView = camera; cameraPosition = position; cameraLookAt = lookAt; }
        private void LateUpdate()
        {
            bool wanted = eveningSignal != null && eveningSignal.activeSelf;
            if (wanted && !showing)
            { showing = true; previousVisibility = playerVisual.enabled; previousRig = rig.enabled; playerVisual.enabled = false; rig.enabled = false; }
            else if (!wanted && showing) Release();
            actors.SetActive(wanted);
            if (!wanted) return;
            kaelo.SetActive(true);
            cameraView.transform.position = cameraPosition; cameraView.transform.LookAt(cameraLookAt); cameraView.fieldOfView = 72;
        }
        private void Release()
        { if (!showing) return; showing = false; if (playerVisual != null) playerVisual.enabled = previousVisibility;
            if (rig != null) { rig.enabled = previousRig; if (cameraView != null) cameraView.fieldOfView = rig.ActiveProfile.FieldOfView; rig.SnapToActiveProfile(); } }
        private void OnDisable() { Release(); if (actors != null) actors.SetActive(false); }
    }
}
