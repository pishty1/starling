#ifndef STARLING_LUNAR_DEPTH
#define STARLING_LUNAR_DEPTH
// Keep the projected silhouette, stereo disparity and interpolation intact.
// Beyond 50 m, map reciprocal view depth to (2/3)/d + 1/150.
// Projection m23 carries the sign for forward and reversed Z. Saturn's
// nearest ring is over 330 scene units away even at the closest pass.
float4 LunarClip(float4 vertex)
{
    float4 clipPos = UnityObjectToClipPos(vertex);
    clipPos.z += UNITY_MATRIX_P._m23 * (max(0.0, clipPos.w - 50.0) / 150.0);
    return clipPos;
}
#endif
