namespace Heart.Api.Sitecore;

/// <summary>GraphQL documents for the Experience Edge schema.</summary>
internal static class Queries
{
    public const string Sites = """
        query Sites {
          site {
            siteInfoCollection {
              name
            }
          }
        }
        """;

    public const string Routes = """
        query Routes($site: String!, $language: String!, $first: Int!, $after: String) {
          site {
            siteInfo(site: $site) {
              routes(language: $language, first: $first, after: $after) {
                pageInfo { hasNext endCursor }
                results {
                  routePath
                  route { id name }
                }
              }
            }
          }
        }
        """;

    public const string Dictionary = """
        query Dictionary($site: String!, $language: String!, $first: Int!, $after: String) {
          site {
            siteInfo(site: $site) {
              dictionary(language: $language, first: $first, after: $after) {
                pageInfo { hasNext endCursor }
                results { key value }
              }
            }
          }
        }
        """;

    public const string Layout = """
        query Layout($site: String!, $routePath: String!, $language: String!) {
          layout(site: $site, routePath: $routePath, language: $language) {
            item {
              rendered
            }
          }
        }
        """;

    public const string Item = """
        query Item($path: String!, $language: String!) {
          item(path: $path, language: $language) {
            id
            name
            path
            url { path }
            template { id name }
            fields(ownFields: false) {
              name
              jsonValue
            }
          }
        }
        """;
}
