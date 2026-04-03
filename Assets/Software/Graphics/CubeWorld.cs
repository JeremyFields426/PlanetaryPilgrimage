using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;

public class CubeWorld : MonoBehaviour
{
    [Header("Settings")]
    public Material Material;
    public int CubeSize = 30;
    public int CellSize = 1;

    public MeshFilter MeshFilter;
    public MeshRenderer MeshRenderer;

    public void Generate()
    {
        Generate(Material, CubeSize, CellSize);
    }

    public void Generate(Material material, int nCubeSize, int nCellSize)
    {
        List<CombineInstance> aMeshes = new();

        foreach (Vector3 direction in CubeUtils.FaceDirections)
        {
            Mesh face = GenerateCubeFaceMesh(nCubeSize, nCellSize, direction);

            CombineInstance combine = new()
            {
                mesh = face,
                transform = transform.localToWorldMatrix
            };

            aMeshes.Add(combine);
        }

        Mesh mesh = new();
        mesh.CombineMeshes(aMeshes.ToArray(), true);

        MeshFilter.sharedMesh = mesh;
        MeshRenderer.sharedMaterial = material;
    }

    public static Mesh GenerateCubeFaceMesh(int nCubeSize, int nCellSize, Vector3 direction)
    {
        Mesh planeMesh = new();

        int nVertexPerRow = (nCubeSize / nCellSize) + 1;
        int nNumberOfVertices = nVertexPerRow * nVertexPerRow;

        Vector3[] aVertices = GetCubeVertices(nVertexPerRow, nNumberOfVertices, nCubeSize, nCellSize, direction);
        int[] aTriangles = GetTriangles(nVertexPerRow, nCubeSize);

        planeMesh.vertices = aVertices;
        planeMesh.triangles = aTriangles;

        planeMesh.RecalculateNormals();

        return planeMesh;
    }

    public static Vector3[] GetCubeVertices(int nVertexPerRow, int nNumberOfVertices, int nCubeSize, int nCellSize, Vector3 upDirection)
    {
        Vector3[] aVertices = new Vector3[nNumberOfVertices];

        CubeUtils.GetRightAndForwardDirectionsFromUp(upDirection, out Vector3 right, out Vector3 forward);

        Vector3 startPosition = upDirection * (nCubeSize * 0.5f) + right * (nCubeSize * 0.5f) + forward * (nCubeSize * 0.5f);

        for (int i = 0; i < nVertexPerRow; i++)
        {
            for (int j = 0; j < nVertexPerRow; j++)
            {
                int nIndex = j + i * nVertexPerRow;
                aVertices[nIndex] = startPosition - right * (i * nCellSize) - forward * (j * nCellSize);
            }
        }

        return aVertices;
    }

    public static int[] GetTriangles(int nVertexPerRow, int nSize)
    {
        int nVertexCount = nVertexPerRow * nVertexPerRow;

        int nSpaceNeededToStoreATriangle = 6;
        int nTrianglesNumber = 2 * nSize * nSize;
        int[] aTriangles = new int[nTrianglesNumber * nSpaceNeededToStoreATriangle];

        int nTriangleCounter = 0;

        for (int i = 0; nTriangleCounter < (nVertexCount - nVertexPerRow); i += 6)
        {
            // Skip edge vertices
            if (i != 0 && ((i / 6) + 1) % nVertexPerRow == 0)
            {
                nTriangleCounter++;
                continue;
            }

            aTriangles[i] = nTriangleCounter;
            aTriangles[i + 1] = nTriangleCounter + nVertexPerRow + 1;
            aTriangles[i + 2] = nTriangleCounter + nVertexPerRow;

            aTriangles[i + 3] = nTriangleCounter;
            aTriangles[i + 4] = nTriangleCounter + 1;
            aTriangles[i + 5] = nTriangleCounter + nVertexPerRow + 1;

            nTriangleCounter++;
        }

        /*
         * Example of triangles with resolution = 1
           triangles[0] = 0;
           triangles[1] = 4;
           triangles[2] = 3;

           triangles[3] = 0;
           triangles[4] = 1;
           triangles[5] = 4;

           triangles[6] = 1;
           triangles[7] = 5;
           triangles[8] = 4;

           triangles[9] = 1;
           triangles[10] = 2;
           triangles[11] = 5;

           triangles[12] = 3;
           triangles[13] = 7;
           triangles[14] = 6;

           triangles[15] = 3;
           triangles[16] = 4;
           triangles[17] = 7;

           triangles[18] = 4;
           triangles[19] = 8;
           triangles[20] = 7;

           triangles[21] = 4;
           triangles[22] = 5;
           triangles[23] = 8;
        */

        return aTriangles;
    }
}