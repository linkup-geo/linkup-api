using Application.Common.Models;
using Riok.Mapperly.Abstractions;

namespace Infrastructure.Identity;

[Mapper(RequiredMappingStrategy = RequiredMappingStrategy.Target)]
public static partial class UserMapper
{
    public static partial User ToUser(this ApplicationUser user);
}
