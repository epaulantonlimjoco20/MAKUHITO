using UnityEngine;
namespace CozyPet
{
    [ExecuteAlways]
    public sealed class PetStageLayout : MonoBehaviour
    {
        [SerializeField] private PetController pet;
        [SerializeField] private RectTransform stage,petShadow;
        private Vector2 oldSize;
        public void Configure(PetController controller,RectTransform viewport,RectTransform shadow) { pet=controller; stage=viewport; petShadow=shadow; oldSize=Vector2.zero; }
        private void LateUpdate()
        {
            if(stage==null || pet==null || pet.Character==null) return;
            if(oldSize==stage.rect.size) return;
            oldSize=stage.rect.size;
            Vector2 ground=new Vector2(0f,stage.rect.yMin+40f);
            pet.ResetPose(ground);
            if(petShadow!=null) petShadow.anchoredPosition=ground;
        }
    }
}
