using UnityEngine;
namespace Cay
{
    public sealed class GripLibrary : ScriptableObject
    {
        public Material[] paint = new Material[4];
        public Mesh[] sleeves = new Mesh[4];
        public Mesh[] hands = new Mesh[24];
    }
}
