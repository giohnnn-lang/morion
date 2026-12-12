using System.Collections.Generic;

namespace Morion.Combat
{
    // The additive effect material (HitFeelData.SparkMaterial) culls back faces, so a flat effect mesh whose
    // triangles happen to wind the other way is simply not drawn (a lane side, half the chevrons, a ring's rim).
    // Flat effects are seen from one side at a time, so drawing both windings costs nothing in brightness and
    // makes them show whichever way they were built and whichever way the camera looks.
    public static class MeshSides
    {
        public static int[] Both(IList<int> tris)
        {
            int n = tris.Count - tris.Count % 3;
            var o = new int[n * 2];
            for (int i = 0; i < n; i++) o[i] = tris[i];
            for (int i = 0; i < n; i += 3)
            {
                o[n + i] = tris[i]; o[n + i + 1] = tris[i + 2]; o[n + i + 2] = tris[i + 1];
            }
            return o;
        }
    }
}
