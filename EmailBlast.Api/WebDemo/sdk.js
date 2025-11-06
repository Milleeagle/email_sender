/**
 * EmailBlast JavaScript SDK
 * Simple fetch-based client for EmailBlast API
 */
class EmailBlastClient {
    constructor(baseUrl, apiKey) {
        this.baseUrl = baseUrl.replace(/\/$/, '');
        this.apiKey = apiKey;
    }

    async request(endpoint, options = {}) {
        const url = `${this.baseUrl}${endpoint}`;
        const headers = {
            'X-API-Key': this.apiKey,
            ...options.headers
        };

        if (options.body && !(options.body instanceof FormData)) {
            headers['Content-Type'] = 'application/json';
            options.body = JSON.stringify(options.body);
        }

        const response = await fetch(url, {
            ...options,
            headers
        });

        if (!response.ok) {
            const error = await response.json().catch(() => ({ error: response.statusText }));
            throw new Error(error.error || `HTTP ${response.status}`);
        }

        return response.json();
    }

    // Templates
    async createTemplate({ name, htmlBody, subject = null, type = 'Template' }) {
        return this.request('/api/templates', {
            method: 'POST',
            body: { name, htmlBody, subject, type }
        });
    }

    async getTemplates({ page = 1, pageSize = 20, type = null } = {}) {
        const params = new URLSearchParams({ page, pageSize });
        if (type) params.append('type', type);
        return this.request(`/api/templates?${params}`);
    }

    async getTemplate(id) {
        return this.request(`/api/templates/${id}`);
    }

    async updateTemplate(id, updates) {
        return this.request(`/api/templates/${id}`, {
            method: 'PUT',
            body: updates
        });
    }

    async deleteTemplate(id) {
        return this.request(`/api/templates/${id}`, {
            method: 'DELETE'
        });
    }

    // Send
    async send({
        to,
        subject = null,
        html = null,
        text = null,
        templateName = null,
        data = null,
        provider = null,
        idempotencyKey = null,
        attachments = null,
        inlineImages = null
    }) {
        return this.request('/api/send', {
            method: 'POST',
            body: {
                to,
                subject,
                html,
                text,
                templateName,
                data,
                provider,
                idempotencyKey,
                attachments,
                inlineImages
            }
        });
    }

    async sendBatch({
        items,
        templateName = null,
        provider = null,
        concurrency = 10
    }) {
        return this.request('/api/send/batch', {
            method: 'POST',
            body: {
                items,
                templateName,
                provider,
                concurrency
            }
        });
    }

    async sendBatchCSV(file, templateName, provider = null, subject = null) {
        const formData = new FormData();
        formData.append('file', file);
        formData.append('templateName', templateName);
        if (provider) formData.append('provider', provider);
        if (subject) formData.append('subject', subject);

        return this.request('/api/send/batch', {
            method: 'POST',
            body: formData
        });
    }

    async getJob(id) {
        return this.request(`/api/send/jobs/${id}`);
    }

    // Uploads
    async uploadInlineImages(files) {
        const formData = new FormData();

        if (Array.isArray(files)) {
            files.forEach(file => formData.append('files', file));
        } else {
            formData.append('files', files);
        }

        return this.request('/api/uploads/inline', {
            method: 'POST',
            body: formData
        });
    }

    // Health
    async health() {
        return this.request('/health');
    }

    async healthReady() {
        return this.request('/health/ready');
    }
}

// Export for Node.js and browser
if (typeof module !== 'undefined' && module.exports) {
    module.exports = EmailBlastClient;
}
