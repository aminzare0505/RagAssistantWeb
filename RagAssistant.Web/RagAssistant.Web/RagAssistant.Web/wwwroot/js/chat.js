export function initMessages(element) {
    if (!element) {
        return;
    }

    element.dataset.stick = "true";

    if (element.__ragScrollHandler) {
        return;
    }

    element.__ragScrollHandler = () => {
        const distance = element.scrollHeight - element.scrollTop - element.clientHeight;
        element.dataset.stick = distance < 80 ? "true" : "false";
    };

    element.addEventListener("scroll", element.__ragScrollHandler, { passive: true });
}

export function scrollIfSticky(element) {
    if (element && element.dataset.stick !== "false") {
        element.scrollTop = element.scrollHeight;
    }
}

export function forceScroll(element) {
    if (!element) {
        return;
    }

    element.dataset.stick = "true";
    element.scrollTop = element.scrollHeight;
}

export async function copyText(text) {
    try {
        if (navigator.clipboard && window.isSecureContext) {
            await navigator.clipboard.writeText(text);
            return true;
        }
    } catch {
        // Fall through to the legacy path.
    }

    try {
        const area = document.createElement("textarea");
        area.value = text;
        area.setAttribute("readonly", "readonly");
        area.style.position = "fixed";
        area.style.opacity = "0";
        document.body.appendChild(area);
        area.select();
        const copied = document.execCommand("copy");
        area.remove();
        return copied;
    } catch {
        return false;
    }
}

export function attachComposer(element, dotNetReference) {
    if (!element || element.__ragComposerHandler) {
        return;
    }

    element.__ragComposerHandler = (event) => {
        // isComposing keeps Enter from sending while an IME (e.g. Persian) is composing.
        if (event.key === "Enter" && !event.shiftKey && !event.isComposing) {
            event.preventDefault();
            dotNetReference.invokeMethodAsync("SendFromKeyboard");
        }
    };

    element.addEventListener("keydown", element.__ragComposerHandler);
}

export function detachComposer(element) {
    if (element && element.__ragComposerHandler) {
        element.removeEventListener("keydown", element.__ragComposerHandler);
        delete element.__ragComposerHandler;
    }
}
