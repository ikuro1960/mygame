// 視線を合わせてEキーでアクションできるオブジェクトの共通インターフェース
public interface IInteractable
{
    string ActionLabel { get; }
    void Interact();
}
