using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(MeshFilter))]
public class NavMeshSurfaceManager : MonoBehaviour
{
    [Header("NavMesh Build")]
    public LayerMask includedLayers = ~0;
    public Vector3 buildBoundsSize = new Vector3(60f, 10f, 60f);
    public Vector3 buildBoundsCenter = Vector3.zero;
    public bool buildOnStart = true;

    private void Start()
    {
        if (buildOnStart)
        {
            BuildNavMesh();
        }
    }

    public void BuildNavMesh()
    {
        var sources = new List<NavMeshBuildSource>();
        NavMeshBuilder.CollectSources(transform, includedLayers, NavMeshCollectGeometry.RenderMeshes, 0, new List<NavMeshBuildMarkup>(), sources);

        var bounds = new Bounds(transform.position + buildBoundsCenter, buildBoundsSize);
        NavMeshData navMeshData = NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByID(0), sources, bounds, transform.position, transform.rotation);

        if (navMeshData != null)
        {
            NavMesh.AddNavMeshData(navMeshData);
        }
    }
}
