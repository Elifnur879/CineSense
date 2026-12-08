using CineSense.Core.Entities;

namespace CineSense.Core.Services;

public interface IModelEgitimService
{
    ModelSurumu DuyguModeliniYenidenEgit(string csvYolu, string ciktiModelYolu);
}