using System.Text.Json;
using AutoMapper;
using InstaParser.Data.Entities;
using InstaParser.Models;

namespace InstaParser;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // From Model to Entity
        CreateMap<InstagramUser, InstagramUserEntity>()
            .ForMember(dest => dest.Posts, opt => opt.Ignore())
            .ForMember(dest => dest.RelatedProfiles, opt => opt.Ignore())
            .ForMember(dest => dest.ExternalUrls, opt => opt.Ignore());

        CreateMap<InstagramPost, InstagramPostEntity>()
            .ForMember(dest => dest.Hashtags, opt => opt.MapFrom(src => JsonSerializer.Serialize(src.Hashtags, (JsonSerializerOptions)null)))
            .ForMember(dest => dest.Mentions, opt => opt.MapFrom(src => JsonSerializer.Serialize(src.Mentions, (JsonSerializerOptions)null)))
            .ForMember(dest => dest.LatestComments, opt => opt.MapFrom(src => JsonSerializer.Serialize(src.LatestComments, (JsonSerializerOptions)null)))
            .ForMember(dest => dest.Images, opt => opt.MapFrom(src => JsonSerializer.Serialize(src.Images, (JsonSerializerOptions)null)))
            .ForMember(dest => dest.ChildPosts, opt => opt.MapFrom(src => JsonSerializer.Serialize(src.ChildPosts, (JsonSerializerOptions)null)))
            .ForMember(dest => dest.InstagramUserId, opt => opt.Ignore())
            .ForMember(dest => dest.InstagramUser, opt => opt.Ignore());

        CreateMap<RelatedProfile, RelatedProfileEntity>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.InstagramUserId, opt => opt.Ignore())
            .ForMember(dest => dest.InstagramUser, opt => opt.Ignore());
        
        CreateMap<ExternalUrl, ExternalUrlEntity>()
            .ForMember(dest => dest.Id, opt => opt.Ignore())
            .ForMember(dest => dest.InstagramUserId, opt => opt.Ignore())
            .ForMember(dest => dest.InstagramUser, opt => opt.Ignore());
    }
} 