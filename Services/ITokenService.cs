using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace CazuelaChapina.Api.Services;

public interface ITokenService
{
    string Create(string email, string role, string issuer, string audience, string key);
}


