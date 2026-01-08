using Unity.Netcode;

public struct BoardState : INetworkSerializable
{
    public int[] pieces; // 16 elements for a 4x4 board

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        if (pieces == null || pieces.Length != 16)
            pieces = new int[16];

        for (int i = 0; i < 16; i++)
            serializer.SerializeValue(ref pieces[i]);
    }
}