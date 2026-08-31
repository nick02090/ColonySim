using Unity.Mathematics;

namespace ColonySim.Colonists
{
    public static class FactionPalette
    {
        public static float4 ForNetworkId(int networkId)
        {
            return networkId switch
            {
                1 => new float4(0.16f, 0.45f, 0.95f, 1f),
                2 => new float4(0.98f, 0.55f, 0.12f, 1f),
                _ => new float4(0.60f, 0.60f, 0.60f, 1f)
            };
        }
    }
}