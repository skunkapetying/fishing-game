using UnityEngine;

public class SceneSpawnPoint : MonoBehaviour
{
    public string spawnId = "Default";

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.2f, 0.8f, 1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, 0.35f);
    }
}
