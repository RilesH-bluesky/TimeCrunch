namespace TimeCrunch.Models
{

    public interface IObjective
    {
        int Id { get; set; }
        string Name { get; set; }
        string Description { get; set; }
    }
}
