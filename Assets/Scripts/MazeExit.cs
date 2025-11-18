using UnityEngine;

public class MazeExit : MonoBehaviour {
    public ParticleSystem exitParticles;
    public Light exitLight;

    void Start() {
        // Set up visual effects
        if (exitLight == null) {
            var lightGO = new GameObject("ExitLight");
            lightGO.transform.SetParent(transform);
            lightGO.transform.localPosition = Vector3.up * 2f;
            exitLight = lightGO.AddComponent<Light>();
            exitLight.type = LightType.Point;
            exitLight.color = Color.green;
            exitLight.range = 10f;
            exitLight.intensity = 2f;
        }

        // Ensure trigger collider exists
        var collider = GetComponent<Collider>();
        if (collider != null) {
            collider.isTrigger = true;
        }
    }

    void OnTriggerEnter(Collider other) {
        if (other.CompareTag("Player")) {
            GameManager gm = FindFirstObjectByType<GameManager>();
            if (gm != null) {
                gm.PlayerReachedExit();
            }
        }
    }
}
