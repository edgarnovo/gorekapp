class GoRekappApp {
    constructor() {
        this.state = {
            isLoading: true,
            isConnected: false,
            connectionStatus: 'checking' // 'checking', 'disconnected', 'connecting', 'connected'
        };

        this.elements = {};
        this.notifications = [];
        this.adManager = null;

        this.init();
    }

    init() {
        this.cacheElements();
        this.bindEvents();
        this.checkInitialState();
        this.initializeAnimations();
        this.initializeAds();

        // Hide loading screen after initial setup
        setTimeout(() => {
            this.hideLoadingScreen();
        }, 1500);
    }

    cacheElements() {
        this.elements = {
            loadingScreen: document.getElementById('loadingScreen'),
            statusDot: document.getElementById('statusDot'),
            statusText: document.getElementById('statusText'),
            connectionCard: document.getElementById('connectionCard'),
            loadingState: document.getElementById('loadingState'),
            connectState: document.getElementById('connectState'),
            connectedState: document.getElementById('connectedState'),
            connectButton: document.getElementById('connectButton'),
            notificationContainer: document.getElementById('notificationContainer')
        };
    }

    bindEvents() {
        // Connect button click
        this.elements.connectButton?.addEventListener('click', (e) => {
            this.handleConnect(e);
        });

        // Handle browser navigation (back/forward)
        window.addEventListener('popstate', () => {
            this.checkInitialState();
        });

        // Handle window resize for responsive adjustments
        window.addEventListener('resize', this.debounce(() => {
            this.handleResize();
        }, 250));

        // Handle visibility change for connection status updates
        document.addEventListener('visibilitychange', () => {
            if (!document.hidden) {
                this.checkConnectionStatus();
            }
        });

        // Keyboard shortcuts
        document.addEventListener('keydown', (e) => {
            // Escape to dismiss notifications
            if (e.key === 'Escape') {
                this.dismissAllNotifications();
            }
            // Space or Enter to connect (when focused on connect button)
            if ((e.key === ' ' || e.key === 'Enter') && document.activeElement === this.elements.connectButton) {
                e.preventDefault();
                this.handleConnect(e);
            }
        });
    }

    checkInitialState() {
        const urlParams = new URLSearchParams(window.location.search);
        const isCallback = urlParams.has('success') || window.location.pathname.includes('callback');
        const errorCode = urlParams.get('error');

        if (errorCode) {
            this.handleConnectionError(errorCode);
        } else if (isCallback) {
            this.handleSuccessfulConnection();
        } else {
            // Simulate checking connection status
            setTimeout(() => {
                this.transitionToDisconnected();
            }, 2000);
        }
    }

    hideLoadingScreen() {
        if (this.elements.loadingScreen) {
            this.elements.loadingScreen.classList.add('fade-out');
            setTimeout(() => {
                this.elements.loadingScreen.style.display = 'none';
            }, 500);
        }
    }

    transitionToDisconnected() {
        this.updateState({
            isLoading: false,
            isConnected: false,
            connectionStatus: 'disconnected'
        });

        this.updateNavStatus('Not Connected', 'status-disconnected');
        this.showConnectionState('connect');
    }

    handleConnect(event) {
        event.preventDefault();

        this.updateState({
            connectionStatus: 'connecting'
        });

        // Add connecting feedback
        this.showNotification('Connecting to Strava...', 'info', 3000);

        // Add button loading state
        const button = this.elements.connectButton;
        if (button) {
            button.style.transform = 'scale(0.98)';
            button.style.filter = 'brightness(0.9)';
        }

        // Redirect after brief delay for user feedback
        setTimeout(() => {
            window.location.href = '/api/strava/auth/start';
        }, 800);
    }

    handleSuccessfulConnection() {
        this.updateState({
            isLoading: false,
            isConnected: true,
            connectionStatus: 'connected'
        });

        this.updateNavStatus('Connected', 'status-connected');
        this.showConnectionState('connected');

        // Clean up URL
        if (window.history.replaceState) {
            window.history.replaceState({}, document.title, '/');
        }

        // Show success notification
        this.showNotification(
            'Successfully connected to Strava! Your future activities will automatically include intelligent weather analysis with performance impact insights.',
            'success',
            8000
        );

        // Add some celebration effects
        this.celebrateConnection();
    }

    handleConnectionError(errorCode) {
        this.updateState({
            isLoading: false,
            isConnected: false,
            connectionStatus: 'disconnected'
        });

        this.updateNavStatus('Connection Failed', 'status-disconnected');
        this.showConnectionState('connect');

        const errorMessage = this.getErrorMessage(errorCode);
        this.showNotification(errorMessage, 'error', 8000);
    }

    getErrorMessage(errorCode) {
        const errorMessages = {
            '1001': 'Please grant both "Read Activities" and "Write Activities" permissions to use GoRekapp.',
            '1002': 'Your Strava connection has expired. Please reconnect your account.',
            '1003': 'No Strava connection found. Please connect your account first.',
            '1004': 'Authentication with Strava failed. Please try connecting again.',
            '2001': 'Unable to connect to Strava. Please try again later.',
            '2002': 'Weather data is temporarily unavailable. Please try again later.',
            '2003': 'Too many requests. Please wait a moment before trying again.',
            '3001': 'The requested activity could not be found.',
            '3002': 'Activity is missing required information for weather lookup.',
            '3003': 'The provided data is invalid. Please check your input.',
            '4001': 'A temporary error occurred. Please try again later.',
            '9999': 'An unexpected error occurred. Please contact support if this persists.'
        };

        return errorMessages[errorCode] || 'An unknown error occurred. Please try again.';
    }

    updateState(newState) {
        this.state = { ...this.state, ...newState };
    }

    updateNavStatus(text, className) {
        if (this.elements.statusText) {
            this.elements.statusText.textContent = text;
        }

        if (this.elements.statusDot) {
            this.elements.statusDot.className = `status-dot ${className}`;
        }
    }

    showConnectionState(state) {
        // Hide all states first
        ['loadingState', 'connectState', 'connectedState'].forEach(stateName => {
            const element = this.elements[stateName];
            if (element) {
                element.style.display = 'none';
                element.classList.remove('active');
            }
        });

        // Show the requested state
        const targetElement = this.elements[`${state}State`];
        if (targetElement) {
            targetElement.style.display = 'block';
            // Add small delay for smooth transition
            setTimeout(() => {
                targetElement.classList.add('active');
            }, 50);
        }
    }

    showNotification(message, type = 'info', duration = 5000) {
        const notification = this.createNotification(message, type);

        this.elements.notificationContainer.appendChild(notification);
        this.notifications.push(notification);

        // Animate in
        requestAnimationFrame(() => {
            notification.classList.add('show');
        });

        // Auto dismiss
        if (duration > 0) {
            setTimeout(() => {
                this.dismissNotification(notification);
            }, duration);
        }

        return notification;
    }

    createNotification(message, type) {
        const notification = document.createElement('div');
        notification.className = `notification ${type}`;

        const icons = {
            success: '✓',
            error: '✕',
            warning: '⚠',
            info: 'ℹ'
        };

        const titles = {
            success: 'Success',
            error: 'Error',
            warning: 'Warning',
            info: 'Information'
        };

        notification.innerHTML = `
            <div class="notification-header">
                <span class="notification-title">
                    <span class="notification-icon">${icons[type] || icons.info}</span>
                    ${titles[type] || titles.info}
                </span>
                <button class="notification-close" aria-label="Close notification">&times;</button>
            </div>
            <div class="notification-message">${message}</div>
        `;

        // Bind close button
        const closeBtn = notification.querySelector('.notification-close');
        closeBtn.addEventListener('click', () => {
            this.dismissNotification(notification);
        });

        // Allow clicking anywhere on notification to dismiss
        notification.addEventListener('click', (e) => {
            if (e.target !== closeBtn) {
                this.dismissNotification(notification);
            }
        });

        return notification;
    }

    dismissNotification(notification) {
        if (notification.parentNode) {
            notification.classList.add('dismissing');
            setTimeout(() => {
                if (notification.parentNode) {
                    notification.parentNode.removeChild(notification);
                }
                this.notifications = this.notifications.filter(n => n !== notification);
            }, 300);
        }
    }

    dismissAllNotifications() {
        this.notifications.forEach(notification => {
            this.dismissNotification(notification);
        });
    }

    celebrateConnection() {
        // Add subtle celebration effects
        const card = this.elements.connectionCard;
        if (card) {
            card.classList.add('celebrate');
            setTimeout(() => {
                card.classList.remove('celebrate');
            }, 2000);
        }

        // Add some visual flair to the success state
        const connectedState = this.elements.connectedState;
        if (connectedState) {
            const details = connectedState.querySelectorAll('.detail-item');
            details.forEach((detail, index) => {
                setTimeout(() => {
                    detail.style.animation = `fadeInUp 0.6s ease-out ${index * 0.1}s both`;
                }, 500);
            });
        }
    }

    checkConnectionStatus() {
        // In a real implementation, this would make an API call to check auth status
        // For now, we'll just maintain the current state
        console.log('Checking connection status...');
    }

    initializeAnimations() {
        // Initialize intersection observer for scroll animations
        this.setupScrollAnimations();

        // Initialize hover effects for feature cards
        this.setupFeatureCardAnimations();
    }

    setupScrollAnimations() {
        const observerOptions = {
            threshold: 0.1,
            rootMargin: '0px 0px -50px 0px'
        };

        const observer = new IntersectionObserver((entries) => {
            entries.forEach(entry => {
                if (entry.isIntersecting) {
                    entry.target.classList.add('aos-animate');
                }
            });
        }, observerOptions);

        // Observe all elements with AOS attributes
        document.querySelectorAll('[data-aos]').forEach(el => {
            observer.observe(el);
        });
    }

    setupFeatureCardAnimations() {
        const featureCards = document.querySelectorAll('.feature-card');

        featureCards.forEach(card => {
            // Add hover animation delays based on position
            card.addEventListener('mouseenter', () => {
                const icon = card.querySelector('.feature-icon-wrapper');
                if (icon) {
                    icon.style.transform = 'rotate(5deg) scale(1.1)';
                }
            });

            card.addEventListener('mouseleave', () => {
                const icon = card.querySelector('.feature-icon-wrapper');
                if (icon) {
                    icon.style.transform = 'rotate(0deg) scale(1)';
                }
            });
        });
    }

    handleResize() {
        // Handle any responsive adjustments if needed
        const isMobile = window.innerWidth < 768;

        // Adjust notification positioning on mobile
        if (isMobile) {
            this.elements.notificationContainer.style.left = '1rem';
            this.elements.notificationContainer.style.right = '1rem';
        } else {
            this.elements.notificationContainer.style.left = 'auto';
            this.elements.notificationContainer.style.right = '1.5rem';
        }
    }

    // Ad Management Methods
    initializeAds() {
        this.adManager = {
            adUnits: [
                { id: 'inlineAd1', type: 'banner', loaded: false, position: 'after-hero' },
                { id: 'inlineAd2', type: 'banner', loaded: false, position: 'between-steps' },
                { id: 'inlineAd3', type: 'banner', loaded: false, position: 'before-footer' }
            ],
            refreshInterval: 45000, // 45 seconds for better user experience
            isAdBlockEnabled: false
        };

        // Initialize ad units
        this.setupAdUnits();

        // Check for ad blocker
        this.detectAdBlocker();

        // Set up lazy loading for ads
        this.setupAdLazyLoading();

        // Set up ad refresh timer
        this.startAdRefreshTimer();
    }

    setupAdUnits() {
        this.adManager.adUnits.forEach(adUnit => {
            const element = document.getElementById(adUnit.id);
            if (element) {
                // Add data attributes for ad configuration
                element.setAttribute('data-ad-type', adUnit.type);
                element.setAttribute('data-ad-loaded', 'false');

                // Add click tracking
                element.addEventListener('click', () => {
                    this.trackAdClick(adUnit.id);
                });
            }
        });
    }

    setupAdLazyLoading() {
        // Use Intersection Observer for lazy loading ads
        if ('IntersectionObserver' in window) {
            const adObserver = new IntersectionObserver((entries) => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        this.loadAd(entry.target.id);
                        adObserver.unobserve(entry.target);
                    }
                });
            }, {
                rootMargin: '100px' // Load ads 100px before they come into view
            });

            // Observe all ad units
            this.adManager.adUnits.forEach(adUnit => {
                const element = document.getElementById(adUnit.id);
                if (element) {
                    adObserver.observe(element);
                }
            });
        } else {
            // Fallback for browsers without Intersection Observer
            this.loadAllAds();
        }
    }

    loadAd(adUnitId) {
        const adUnit = this.adManager.adUnits.find(unit => unit.id === adUnitId);
        const element = document.getElementById(adUnitId);

        if (!adUnit || !element || adUnit.loaded) return;

        // Simulate ad loading (replace with actual ad network code)
        // this.simulateAdLoad(element, adUnit);
        (adsbygoogle = window.adsbygoogle || []).push({});

        adUnit.loaded = true;
        element.setAttribute('data-ad-loaded', 'true');
    }

    simulateAdLoad(element, adUnit) {
        // This is where you'd integrate with Google AdSense, Media.net, etc.
        // For now, we'll show placeholder with loading animation

        const placeholder = element.querySelector('.ad-placeholder');
        if (placeholder) {
            // Add loading state
            placeholder.classList.add('loading');

            // Simulate network delay
            setTimeout(() => {
                placeholder.classList.remove('loading');

                // For demo purposes, replace placeholder with sample ad content
                this.renderSampleAd(placeholder, adUnit);
            }, Math.random() * 2000 + 500); // Random delay between 0.5-2.5s
        }
    }

    renderSampleAd(placeholder, adUnit) {
        // Replace this with actual ad network integration
        const sampleAds = [
            {
                title: "Fitness Tracker Pro",
                description: "Track your runs with precision - Get 30% off premium features",
                image: "🏃‍♂️",
                color: "var(--primary-500)",
                cta: "Get Started"
            },
            {
                title: "Weather App Premium",
                description: "Detailed forecasts for athletes - Perfect training companion",
                image: "🌤️",
                color: "var(--secondary-500)",
                cta: "Learn More"
            },
            {
                title: "Running Gear Sale",
                description: "Up to 50% off running shoes - Limited time offer",
                image: "👟",
                color: "var(--success-500)",
                cta: "Shop Now"
            },
            {
                title: "Sports Nutrition",
                description: "Fuel your performance with premium supplements",
                image: "💪",
                color: "var(--warning-500)",
                cta: "Explore"
            }
        ];

        const randomAd = sampleAds[Math.floor(Math.random() * sampleAds.length)];

        placeholder.innerHTML = `
            <div style="
                display: flex;
                align-items: center;
                justify-content: space-between;
                padding: var(--spacing-6);
                height: 100%;
                background: linear-gradient(135deg, ${randomAd.color}10 0%, ${randomAd.color}20 100%);
                border: none;
                cursor: pointer;
                gap: var(--spacing-4);
            ">
                <div style="display: flex; align-items: center; gap: var(--spacing-4); flex: 1;">
                    <div style="font-size: 3rem; flex-shrink: 0;">${randomAd.image}</div>
                    <div style="flex: 1;">
                        <h4 style="color: ${randomAd.color}; margin: 0 0 var(--spacing-1) 0; font-weight: 600; font-size: var(--font-size-lg);">${randomAd.title}</h4>
                        <p style="color: var(--neutral-600); font-size: var(--font-size-sm); margin: 0; line-height: 1.4;">${randomAd.description}</p>
                    </div>
                </div>
                <div style="display: flex; flex-direction: column; align-items: center; gap: var(--spacing-2);">
                    <button style="
                        background: ${randomAd.color};
                        color: white;
                        border: none;
                        padding: var(--spacing-2) var(--spacing-4);
                        border-radius: var(--radius-md);
                        font-weight: 500;
                        font-size: var(--font-size-sm);
                        cursor: pointer;
                        transition: all var(--transition-fast);
                        white-space: nowrap;
                    " onmouseover="this.style.opacity='0.9'" onmouseout="this.style.opacity='1'">
                        ${randomAd.cta}
                    </button>
                    <div style="font-size: var(--font-size-xs); color: var(--neutral-400); text-align: center;">Ad</div>
                </div>
            </div>
        `;
    }

    loadAllAds() {
        this.adManager.adUnits.forEach(adUnit => {
            this.loadAd(adUnit.id);
        });
    }

    startAdRefreshTimer() {
        // Refresh ads periodically for engaged users
        setInterval(() => {
            if (document.visibilityState === 'visible') {
                this.refreshVisibleAds();
            }
        }, this.adManager.refreshInterval);
    }

    refreshVisibleAds() {
        this.adManager.adUnits.forEach(adUnit => {
            const element = document.getElementById(adUnit.id);
            if (element && this.isElementInViewport(element)) {
                // Mark as not loaded and reload
                adUnit.loaded = false;
                this.loadAd(adUnit.id);
            }
        });
    }

    isElementInViewport(el) {
        const rect = el.getBoundingClientRect();
        return (
            rect.top >= 0 &&
            rect.left >= 0 &&
            rect.bottom <= (window.innerHeight || document.documentElement.clientHeight) &&
            rect.right <= (window.innerWidth || document.documentElement.clientWidth)
        );
    }

    detectAdBlocker() {
        // Simple ad blocker detection
        const testAd = document.createElement('div');
        testAd.innerHTML = '&nbsp;';
        testAd.className = 'adsbox';
        testAd.style.position = 'absolute';
        testAd.style.left = '-9999px';
        document.body.appendChild(testAd);

        setTimeout(() => {
            if (testAd.offsetHeight === 0) {
                this.adManager.isAdBlockEnabled = true;
                this.handleAdBlockerDetected();
            }
            document.body.removeChild(testAd);
        }, 100);
    }

    handleAdBlockerDetected() {
        console.log('Ad blocker detected - showing alternative content');
        // You could show a message asking users to disable ad blocker
        // or show alternative content/promotions
    }

    trackAdClick(adUnitId) {
        // Track ad clicks for analytics
        console.log(`Ad clicked: ${adUnitId}`);

        // Send to analytics (Google Analytics, custom tracking, etc.)
        if (window.gtag) {
            window.gtag('event', 'ad_click', {
                'ad_unit_id': adUnitId,
                'custom_parameter': 'sidebar_ad'
            });
        }
    }

    // Utility function for debouncing
    debounce(func, wait) {
        let timeout;
        return function executedFunction(...args) {
            const later = () => {
                clearTimeout(timeout);
                func(...args);
            };
            clearTimeout(timeout);
            timeout = setTimeout(later, wait);
        };
    }
}

// Additional CSS for dynamic animations
const additionalStyles = `
    .notification {
        opacity: 0;
        transform: translateX(100%);
        transition: all 0.3s ease-out;
    }
    
    .notification.show {
        opacity: 1;
        transform: translateX(0);
    }
    
    .notification.dismissing {
        opacity: 0;
        transform: translateX(100%);
        max-height: 0;
        margin: 0;
        padding-top: 0;
        padding-bottom: 0;
    }
    
    .connection-card.celebrate {
        animation: celebrate 2s ease-out;
    }
    
    .card-state.active {
        animation: fadeInScale 0.6s ease-out;
    }
    
    .feature-icon-wrapper {
        transition: transform 0.3s ease-out;
    }
    
    .notification-icon {
        margin-right: 0.5rem;
    }
    
    @keyframes celebrate {
        0%, 100% { transform: scale(1); }
        50% { transform: scale(1.02); }
    }
    
    @keyframes fadeInScale {
        from {
            opacity: 0;
            transform: scale(0.95);
        }
        to {
            opacity: 1;
            transform: scale(1);
        }
    }
    
    /* Loading bar improvements */
    .card-loading .loading-bar-fill {
        background: linear-gradient(
            90deg, 
            transparent 0%, 
            var(--primary-500) 20%, 
            var(--secondary-500) 80%, 
            transparent 100%
        );
        background-size: 200% 100%;
        animation: shimmer 2s infinite;
    }
    
    @keyframes shimmer {
        0% { background-position: -200% 0; }
        100% { background-position: 200% 0; }
    }
    
    /* Enhanced button interactions */
    .connect-button {
        position: relative;
        overflow: hidden;
    }
    
    .connect-button::after {
        content: '';
        position: absolute;
        top: 50%;
        left: 50%;
        width: 0;
        height: 0;
        border-radius: 50%;
        background: rgba(252, 76, 2, 0.2);
        transform: translate(-50%, -50%);
        transition: width 0.6s, height 0.6s;
    }
    
    .connect-button:active::after {
        width: 300px;
        height: 300px;
    }
    
    /* Step timeline enhancements */
    .step-item {
        opacity: 0;
        transform: translateY(20px);
        transition: all 0.6s ease-out;
    }
    
    .step-item.aos-animate {
        opacity: 1;
        transform: translateY(0);
    }
    
    /* Success checkmark enhancement */
    .success-checkmark {
        animation: successPulse 2s ease-out;
    }
    
    @keyframes successPulse {
        0%, 100% { transform: scale(1); }
        50% { transform: scale(1.05); }
    }
`;

// Inject additional styles
const styleSheet = document.createElement('style');
styleSheet.textContent = additionalStyles;
document.head.appendChild(styleSheet);

// Initialize the app when DOM is loaded
document.addEventListener('DOMContentLoaded', () => {
    window.GoRekappApp = new GoRekappApp();
});

// Handle service worker registration for PWA capabilities (future enhancement)
if ('serviceWorker' in navigator) {
    window.addEventListener('load', () => {
        // Service worker registration would go here for PWA support
        console.log('GoRekapp loaded successfully');
    });
}