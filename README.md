# Umb.PageInspector

A backoffice **Page Inspector** for **Umbraco 17, 18 and 19**. It analyses the content page you are
editing and shows its structure, status, SEO, media and links in one side panel. Click any item to
jump straight to that field.

![Page Inspector panel](https://raw.githubusercontent.com/Nikhilgirirajdigital/Umb.PageInspector/main/page-inspector-panel.png)

## Features

- **Page content and properties** - every tab, group and property with its current value, including nested blocks.
- **Content status** - published state and empty optional fields. Empty required fields are highlighted in red in the property list.
- **SEO metadata** - checks the title, description, canonical, robots, Open Graph and Twitter fields you map.
- **Media and images** - type, dimensions, size, and whether an item is missing, has no file or is in the recycle bin.
- **Links and navigation** - internal, external and media links with their target status.
- **Click to jump** - opens the right tab, scrolls to the field and highlights it.

## Compatibility

| Umbraco CMS | .NET    |
| ----------- | ------- |
| 17          | .NET 10 |
| 18          | .NET 10 |
| 19          | .NET 11 |

The same package version works on all three.

## Installation

```bash
dotnet add package Umb.PageInspector
```

No additional wiring is required.

## Usage

1. Open a content page in the backoffice.
2. Click **Page Inspector** next to **Save and preview**.
3. Review the report and click any item to jump to its field.

![Media and links report](https://raw.githubusercontent.com/Nikhilgirirajdigital/Umb.PageInspector/main/page-inspector-media-links.png)

## SEO configuration

Go to **Settings > Third Party > Page Inspector**, select the composition that holds your SEO
properties and map each SEO role to a property. The mapping applies to every page that uses that
composition.

![SEO configuration](https://raw.githubusercontent.com/Nikhilgirirajdigital/Umb.PageInspector/main/page-inspector-seo-configuration.png)

The mapping is saved in `umbraco/Data/pageinspector-seo-config.json`. Include this file in your
deployment if you want the same mapping in every environment.

## Optional settings

Defaults are shown below. Add the section to `appsettings.json` only to change them.

```json
{
  "Umbraco": {
    "PageInspector": {
      "Seo": {
        "TitleAliases": ["seoTitle", "metaTitle"],
        "DescriptionAliases": ["metaDescription", "seoDescription"]
      },
      "EnableLinkChecks": true,
      "EnableLocationLookup": false,
      "MaxStructureDepth": 20
    }
  }
}
```

The SEO aliases are used for pages without a mapped SEO composition.

## Security and privacy

- The API requires backoffice authentication. Inspecting a page needs access to the **Content**
  section, and SEO configuration needs access to the **Settings** section.
- User start nodes and browse permissions are respected.
- Page Inspector never changes your content.
- No content leaves your site by default. If you set `EnableLocationLookup` to `true`, map coordinates
  without a place name are sent to OpenStreetMap Nominatim to look up the name.

## Support

For issues or feature requests, create an issue in the
[project repository](https://github.com/Nikhilgirirajdigital/Umb.PageInspector/issues).

## Author

**Giriraj Digital**

## License

This project is licensed under the **MIT License**.
