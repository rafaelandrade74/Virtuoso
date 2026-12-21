window.StudioBridge = {
    _dotnetRef: null,
    _iframe: null,
    _ready: false,

    init: function (dotnetRef, iframeId) {
        this._dotnetRef = dotnetRef;
        this._iframe = document.getElementById(iframeId);
        this._ready = false;

        window.addEventListener('message', (event) => {
            const msg = event.data;
            if (!msg || !msg.type) return;

            switch (msg.type) {
                case 'virtuoso:ready':
                    this._ready = true;
                    if (this._dotnetRef)
                        this._dotnetRef.invokeMethodAsync('OnStudioReady');
                    break;
                case 'virtuoso:data':
                    if (this._dotnetRef)
                        this._dotnetRef.invokeMethodAsync('OnStudioData', JSON.stringify(msg));
                    break;
                case 'virtuoso:pong':
                    this._ready = true;
                    break;
            }
        });
    },

    sendNotes: function (notesJson) {
        if (this._iframe && this._iframe.contentWindow) {
            const data = JSON.parse(notesJson);
            this._iframe.contentWindow.postMessage({
                type: 'virtuoso:load',
                notes: data.notes,
                bpm: data.bpm
            }, '*');
        }
    },

    requestNotes: function () {
        if (this._iframe && this._iframe.contentWindow) {
            this._iframe.contentWindow.postMessage({ type: 'virtuoso:get' }, '*');
        }
    },

    isReady: function () {
        return this._ready;
    },

    dispose: function () {
        this._dotnetRef = null;
        this._iframe = null;
    }
};
