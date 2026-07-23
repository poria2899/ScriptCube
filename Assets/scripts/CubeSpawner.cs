using UnityEngine;

public class CubeSpawner : MonoBehaviour
{
    public GameObject cubeletPrefab; // assign Prefabs/Cubelet.prefab
    public Transform rubikParent; // create an empty GameObject named "Rubik" and link it
    public float spacing = 1.02f; // small gap to avoid z-fighting

    void Start()
    {
        if (cubeletPrefab == null)
        {
            Debug.LogError("CubeSpawner: cubeletPrefab not assigned.");
            return;
        }

        if (rubikParent == null)
        {
            GameObject rp = new GameObject("Rubik");
            rubikParent = rp.transform;
        }

        SpawnCube();
        
    }

    void SpawnCube()
    {
        // center the cube at origin; indices -1,0,1
        for (int x = -1; x <= 1; x++)
        {
            for (int y = -1; y <= 1; y++)
            {
                for (int z = -1; z <= 1; z++)
                {
                    Vector3 pos = new Vector3(x * spacing, y * spacing, z * spacing);
                    GameObject go = Instantiate(cubeletPrefab, pos, Quaternion.identity, rubikParent);
                    go.name = $"Cubelet_{x + 1}_{y + 1}_{z + 1}"; // 1..3 based index naming
                    Cubelet cubelet = go.GetComponent<Cubelet>();
                    if (cubelet != null)
                    {
                        cubelet.Init(new Vector3Int(x, y, z));
                    }
                }
            }
        }
    }
  
}
