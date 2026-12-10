namespace LibraryAPI
{
    public interface IDataBaseWorker<T, S>
    {
        Task<IEnumerable<T>> Get();
        Task<T?> GetByID(int id);
        Task<int> Post(T obj);
        Task<bool> Put(S obj);
        Task<bool> DeleteByID(int id);
    }
}
