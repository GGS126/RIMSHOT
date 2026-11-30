using UnityEngine;

namespace Rimshot
{
    // Optional art layers are independent of gameplay and of the authored arena.
    public sealed class StageAssetDressing : MonoBehaviour
    {
        private void Awake()
        {
            AddLayer("StageEquipment/Equipment");
            AddLayer("LocalStageArt/FactoryDressing");
        }

        private void AddLayer(string path)
        {
            var prefab = Resources.Load<GameObject>(path);
            if (prefab == null) return;
            var instance = Instantiate(prefab, transform, false);
            instance.name = prefab.name;
        }
    }
}
