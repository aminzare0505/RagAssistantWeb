/*
 * Keeps document head metadata in sync during Blazor client-side navigation.
 * Updates the existing server-rendered elements in place; never creates duplicates.
 */
(function () {
    "use strict";

    function upsertMeta(attribute, key, content) {
        var selector = 'meta[' + attribute + '="' + key + '"]';
        var element = document.head.querySelector(selector);

        if (content === null || content === undefined || content === "") {
            if (element) {
                element.parentNode.removeChild(element);
            }
            return;
        }

        if (!element) {
            element = document.createElement("meta");
            element.setAttribute(attribute, key);
            document.head.appendChild(element);
        }

        element.setAttribute("content", content);
    }

    function upsertCanonical(href) {
        var element = document.head.querySelector('link[rel="canonical"]');

        if (!href) {
            if (element) {
                element.parentNode.removeChild(element);
            }
            return;
        }

        if (!element) {
            element = document.createElement("link");
            element.setAttribute("rel", "canonical");
            document.head.appendChild(element);
        }

        element.setAttribute("href", href);
    }

    function removeOpenGraph() {
        var nodes = document.head.querySelectorAll('meta[property^="og:"]');
        for (var i = 0; i < nodes.length; i++) {
            nodes[i].parentNode.removeChild(nodes[i]);
        }
    }

    window.ragSeo = {
        apply: function (metadata) {
            if (!metadata) {
                return;
            }

            document.title = metadata.title || "";

            upsertMeta("name", "description", metadata.description);
            upsertMeta("name", "robots", metadata.robots);
            upsertCanonical(metadata.canonical);

            if (metadata.openGraph) {
                upsertMeta("property", "og:type", "website");
                upsertMeta("property", "og:site_name", metadata.siteName);
                upsertMeta("property", "og:title", metadata.title);
                upsertMeta("property", "og:description", metadata.description);
                upsertMeta("property", "og:locale", metadata.locale);
                upsertMeta("property", "og:url", metadata.canonical);
            } else {
                removeOpenGraph();
            }
        }
    };
})();
