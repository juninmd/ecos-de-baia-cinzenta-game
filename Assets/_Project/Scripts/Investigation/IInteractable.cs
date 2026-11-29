namespace Ecos.Investigation
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract { get; }
        void Interact(UnityEngine.GameObject interactor);
    }
}
