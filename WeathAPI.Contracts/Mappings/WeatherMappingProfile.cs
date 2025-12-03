using AutoMapper;
using WeathAPI.Contracts;
using WeathAPI.Models;

namespace WeathAPI.Mappings
{
    public class WeatherMappingProfile : Profile
    {
        public WeatherMappingProfile()
        {
            CreateMap<WeatherData, WeatherResponse>();
        }
    }
}