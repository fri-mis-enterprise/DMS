document.addEventListener('DOMContentLoaded', function () {
    const form = document.getElementById('uploadForm');
    const fields = form.querySelectorAll('input:not([type=hidden]), select, textarea');
    const fileInput = document.getElementById('fileInput');
    const uploadButton = document.getElementById('uploadButton');
    const buttonText = uploadButton.querySelector('.button-text');
    const spinner = uploadButton.querySelector('.spinner-border');
    const cancelContainer = document.getElementById('cancelUploadContainer');
    const cancelButton = document.getElementById('cancelUploadButton');
    const status = document.getElementById('uploadStatus');
    const message = document.getElementById('uploadMessage');
    const progressContainer = document.getElementById('uploadProgressContainer');
    const progress = document.getElementById('uploadProgress');
    const progressBar = document.getElementById('uploadProgressBar');
    const transferred = document.getElementById('uploadTransferred');
    let activeRequest = null;

    function showMessage(text, kind) {
        status.className = 'alert alert-' + kind;
        message.textContent = text;
    }

    function setBusy(busy) {
        fields.forEach(field => { field.disabled = busy; });
        if (typeof $ !== 'undefined') {
            $(form).find('select').trigger('change.select2');
        }
        uploadButton.disabled = busy;
        spinner.classList.toggle('d-none', !busy);
        cancelContainer.classList.toggle('d-none', !busy);
        cancelButton.disabled = !busy;
    }

    function finish(text, kind, retry) {
        activeRequest = null;
        setBusy(false);
        progressContainer.classList.add('d-none');
        buttonText.textContent = retry ? 'Retry upload' : 'Upload';
        showMessage(text, kind);
    }

    function showSaving() {
        if (!activeRequest) {
            return;
        }
        cancelButton.disabled = true;
        buttonText.textContent = 'Saving...';
        progressContainer.classList.add('d-none');
        showMessage('Transfer complete. Validating and saving your document. Please keep this page open.', 'info');
    }

    form.addEventListener('submit', function (event) {
        event.preventDefault();
        if (activeRequest) {
            return;
        }

        const isValid = typeof $ !== 'undefined' && $.validator
            ? $(form).valid()
            : form.checkValidity();
        if (!isValid) {
            return;
        }

        const file = fileInput.files[0];
        if (!file || file.size === 0 || file.size > Number(fileInput.dataset.maxFileSize)
            || !file.name.toLowerCase().endsWith('.pdf')) {
            showMessage('Please select a non-empty PDF file no larger than 20 MB.', 'danger');
            return;
        }

        const data = new FormData(form);
        const request = new XMLHttpRequest();
        activeRequest = request;
        setBusy(true);
        buttonText.textContent = 'Uploading...';
        progress.setAttribute('aria-valuenow', '0');
        progressBar.style.width = '0%';
        progressBar.textContent = '0%';
        transferred.textContent = '';
        progressContainer.classList.remove('d-none');
        showMessage('Uploading to DMS. A slow connection may take longer. Keep this page open.', 'info');

        request.upload.addEventListener('progress', function (uploadEvent) {
            if (!uploadEvent.lengthComputable) {
                progress.removeAttribute('aria-valuenow');
                return;
            }

            const percentage = Math.min(100, Math.floor((uploadEvent.loaded / uploadEvent.total) * 100));
            progress.setAttribute('aria-valuenow', String(percentage));
            progressBar.style.width = percentage + '%';
            progressBar.textContent = percentage + '%';
            transferred.textContent = (uploadEvent.loaded / (1024 * 1024)).toFixed(1)
                + ' of ' + (uploadEvent.total / (1024 * 1024)).toFixed(1) + ' MB sent to DMS';
        });
        request.upload.addEventListener('load', showSaving);

        request.addEventListener('load', function () {
            const result = request.response;
            if (request.status >= 200 && request.status < 300 && result?.success === true) {
                fileInput.value = '';
                finish(result.message, 'success', false);
                return;
            }

            if (result?.errors && typeof $ !== 'undefined' && $.validator) {
                const errors = {};
                for (const [name, messages] of Object.entries(result.errors)) {
                    if (messages.length) {
                        errors[name] = messages.join(' ');
                    }
                }
                setBusy(false);
                $(form).validate().showErrors(errors);
            }

            let errorMessage = result?.message;
            if (!errorMessage) {
                if (request.status === 413) {
                    errorMessage = 'The server rejected the upload size. Select a PDF no larger than 20 MB.';
                } else if (request.status === 400) {
                    errorMessage = 'The request was rejected. Refresh this page and select the file again before retrying.';
                } else if (request.status === 401 || request.status === 403) {
                    errorMessage = 'Your session expired or upload access changed. Sign in again in another tab, then retry.';
                } else {
                    errorMessage = 'DMS could not confirm the upload. Check Uploaded Files in another tab before retrying. Your session may have expired or DMS may be under maintenance.';
                }
            }
            finish(errorMessage, 'danger', true);
        });
        request.addEventListener('error', function () {
            finish('Connection lost. Check your internet connection and Uploaded Files in another tab before retrying. Your selected file and details are still here.', 'danger', true);
        });
        request.addEventListener('abort', function () {
            finish('Upload stopped. Your selected file and details are still here. If the transfer had already finished, check Uploaded Files before retrying.', 'warning', true);
        });
        request.addEventListener('timeout', function () {
            finish('The upload timed out. Check Uploaded Files in another tab before retrying.', 'danger', true);
        });

        try {
            request.open('POST', form.action);
            request.responseType = 'json';
            request.setRequestHeader('X-Requested-With', 'XMLHttpRequest');
            request.send(data);
        } catch {
            finish('The upload could not start. Check your connection and retry.', 'danger', true);
        }
    });

    cancelButton.addEventListener('click', function () {
        if (!cancelButton.disabled) {
            activeRequest?.abort();
        }
    });

    window.addEventListener('beforeunload', function (event) {
        if (activeRequest) {
            event.preventDefault();
            event.returnValue = '';
        }
    });
});
