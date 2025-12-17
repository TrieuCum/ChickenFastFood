// Wait for Vue to be available
(function() {
    console.log('app.js loaded, checking Vue...');
    
    // Wait a bit for Vue to load if it's still loading
    function initVue() {
        if (typeof Vue === 'undefined') {
            console.error('Vue.js is not loaded! Retrying in 100ms...');
            setTimeout(initVue, 100);
            return;
        }
        
        console.log('Vue.js found! Initializing app...');
        const { createApp, ref, computed, onMounted, onBeforeUnmount, watch } = Vue;

// API Service
const apiService = {
    baseURL: window.location.origin,
    token: localStorage.getItem('token') || null,

    getHeaders() {
        const headers = { 'Content-Type': 'application/json' };
        // Đọc lại token từ localStorage để đảm bảo đồng bộ
        this.token = localStorage.getItem('token');
        if (this.token) {
            headers['Authorization'] = `Bearer ${this.token}`;
        }
        return headers;
    },

    async request(method, url, data = null) {
        try {
            const config = {
                method,
                url: `${this.baseURL}${url}`,
                headers: this.getHeaders()
            };
            if (data) {
                config.data = data;
            }
            
            // Debug: log request
            console.log(`[API] ${method} ${url}`, {
                hasToken: !!this.token,
                headers: config.headers
            });
            
            const response = await axios(config);
            return response.data;
        } catch (error) {
            console.error(`[API Error] ${method} ${url}:`, error);
            if (error.response) {
                const status = error.response.status;
                let message = error.response.data?.message || error.message;
                
                // Better error messages
                if (status === 401) {
                    message = 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.';
                    // Clear invalid token
                    this.token = null;
                    localStorage.removeItem('token');
                } else if (status === 403) {
                    message = 'Bạn không có quyền thực hiện thao tác này.';
                } else if (status === 404) {
                    message = 'Không tìm thấy dữ liệu.';
                }
                
                throw {
                    message,
                    status
                };
            }
            throw { message: 'Lỗi kết nối đến server', status: 0 };
        }
    },

    // Auth APIs
    async register(data) {
        return this.request('POST', '/api/auth/register', data);
    },

    async login(data) {
        const result = await this.request('POST', '/api/auth/login', data);
        this.token = result.token;
        localStorage.setItem('token', this.token);
        return result;
    },

    async getMe() {
        return this.request('GET', '/api/me');
    },

    // Food APIs
    async getFoods() {
        return this.request('GET', '/api/foods');
    },

    async getFood(id) {
        return this.request('GET', `/api/foods/${id}`);
    },

    async searchFoods(query) {
        return this.request('GET', `/api/search?q=${encodeURIComponent(query)}`);
    },

    async advancedSearch(params) {
        const queryParams = new URLSearchParams();
        if (params.name) queryParams.append('name', params.name);
        if (params.minPrice) queryParams.append('minPrice', params.minPrice);
        if (params.maxPrice) queryParams.append('maxPrice', params.maxPrice);
        if (params.foodTypeId) queryParams.append('foodTypeId', params.foodTypeId);
        if (params.description) queryParams.append('description', params.description);
        return this.request('GET', `/api/search/advanced?${queryParams.toString()}`);
    },

    async getFoodTypes() {
        return this.request('GET', '/api/foodtypes');
    },

    // Combo APIs
    async getCombos() {
        return this.request('GET', '/api/combos');
    },

    async getCombo(id) {
        return this.request('GET', `/api/combos/${id}`);
    },

    // Order APIs
    async createOrder(data) {
        return this.request('POST', '/api/orders', data);
    },

    async getMyOrders() {
        return this.request('GET', '/api/orders/my');
    },

    async getOrder(id) {
        return this.request('GET', `/api/orders/${id}`);
    },

    async updateMyOrderStatus(orderId, status) {
        const response = await fetch(`${this.baseURL}/api/orders/${orderId}/status?status=${encodeURIComponent(status)}`, {
            method: 'PUT',
            headers: this.getHeaders()
        });
        if (!response.ok) throw await response.json();
        return response.json();
    },

    // Profile API
    async updateProfile(data) {
        return this.request('PUT', '/api/me', data);
    },

    // Admin APIs
    async createFood(data) {
        return this.request('POST', '/api/admin/fooditems', data);
    },

    async updateFood(id, data) {
        return this.request('PUT', `/api/admin/fooditems/${id}`, data);
    },

    async deleteFood(id) {
        return this.request('DELETE', `/api/admin/fooditems/${id}`);
    },

    async getAdminUsers() {
        return this.request('GET', '/api/admin/users');
    },

    async updateUser(id, data) {
        return this.request('PUT', `/api/admin/users/${id}`, data);
    },

    async deleteUser(id) {
        return this.request('DELETE', `/api/admin/users/${id}`);
    },

    async createCombo(data) {
        return this.request('POST', '/api/admin/combos', data);
    },

    async updateCombo(id, data) {
        return this.request('PUT', `/api/admin/combos/${id}`, data);
    },

    async deleteCombo(id) {
        return this.request('DELETE', `/api/admin/combos/${id}`);
    },

    async getAdminOrders(status = '') {
        const url = status ? `/api/admin/orders?status=${status}` : '/api/admin/orders';
        return this.request('GET', url);
    },

    async updateOrderStatus(orderId, status) {
        const response = await fetch(`${this.baseURL}/api/admin/orders/${orderId}/status?status=${encodeURIComponent(status)}`, {
            method: 'PUT',
            headers: this.getHeaders()
        });
        if (!response.ok) throw await response.json();
        return response.json();
    },

    async deleteOrder(id) {
        return this.request('DELETE', `/api/admin/orders/${id}`);
    }
};

createApp({
    setup() {
        // State
        const currentView = ref('home');
        const loading = ref(false);
        const error = ref('');
        const user = ref(null);
        const foods = ref([]);
        const foodTypes = ref([]);
        const combos = ref([]);
        // Load cart from localStorage and ensure data types are correct
        const loadCartFromStorage = () => {
            try {
                const cartData = JSON.parse(localStorage.getItem('cart') || '[]');
                // Ensure price is a number for all items
                return cartData.map(item => ({
                    ...item,
                    price: typeof item.price === 'string' ? parseFloat(item.price) : (item.price || 0),
                    quantity: typeof item.quantity === 'string' ? parseInt(item.quantity) : (item.quantity || 1),
                    foodId: typeof item.foodId === 'string' ? parseInt(item.foodId) : item.foodId
                }));
            } catch (e) {
                console.error('Error loading cart:', e);
                return [];
            }
        };
        const cart = ref(loadCartFromStorage());
        const searchQuery = ref('');
        const selectedType = ref('');
        const myOrders = ref([]);
        const adminUsers = ref([]);
        const adminOrders = ref([]);
        const selectedCombo = ref(null);
        const selectedOrder = ref(null);
        const adminTab = ref('foods');
        const showCartDropdown = ref(false);
        const showUserDropdown = ref(false);
        const orderTimers = ref({}); // Store timers for each order: { orderId: { remaining: seconds, status: 'Preparing'|'Delivering' } }
        
        // Watch adminTab to load data when switching tabs
        Vue.watch(adminTab, async (newTab) => {
            if (newTab === 'users' && user.value?.role === 'Admin') {
                await loadAdminUsers();
            } else if (newTab === 'orders' && user.value?.role === 'Admin') {
                await loadAdminOrders();
            }
        });
        const orderStatusFilter = ref('');
        
        // Modals
        const showLogin = ref(false);
        const showRegister = ref(false);
        const showAddFood = ref(false);
        const showAddCombo = ref(false);
        const showAdvancedSearch = ref(false);
        const editingFood = ref(null);
        const editingCombo = ref(null);
        const editingUser = ref(null);
        
        // Forms
        const loginForm = ref({ username: '', password: '' });
        const registerForm = ref({ username: '', password: '', fullName: '', email: '' });
        const foodForm = ref({ name: '', description: '', price: 0, foodTypeId: null, imageUrl: '' });
        const comboForm = ref({ name: '', description: '', price: 0, imageUrl: '' });
        const userForm = ref({ fullName: '', email: '' });
        const profileForm = ref({ fullName: '', email: '', avatarUrl: '' });
        const advancedSearch = ref({ name: '', minPrice: null, maxPrice: null, foodTypeId: null, description: '' });
        
        // Toast
        const toast = ref({ show: false, message: '', type: '' });
        
        // Form Validation Errors
        const formErrors = ref({
            login: {},
            register: {},
            food: {},
            combo: {},
            profile: {}
        });
        
        // Form Validation Functions
        const validateLoginForm = () => {
            const errors = {};
            if (!loginForm.value.username.trim()) {
                errors.username = 'Tên đăng nhập là bắt buộc';
            }
            if (!loginForm.value.password) {
                errors.password = 'Mật khẩu là bắt buộc';
            }
            formErrors.value.login = errors;
            return Object.keys(errors).length === 0;
        };
        
        const validateRegisterForm = () => {
            const errors = {};
            if (!registerForm.value.username.trim()) {
                errors.username = 'Tên đăng nhập là bắt buộc';
            } else if (registerForm.value.username.length < 3) {
                errors.username = 'Tên đăng nhập phải có ít nhất 3 ký tự';
            } else if (!/^[a-zA-Z0-9_]+$/.test(registerForm.value.username)) {
                errors.username = 'Tên đăng nhập chỉ được chứa chữ cái, số và dấu gạch dưới';
            }
            
            if (!registerForm.value.password) {
                errors.password = 'Mật khẩu là bắt buộc';
            } else if (registerForm.value.password.length < 6) {
                errors.password = 'Mật khẩu phải có ít nhất 6 ký tự';
            }
            
            if (!registerForm.value.fullName.trim()) {
                errors.fullName = 'Họ tên là bắt buộc';
            }
            
            if (!registerForm.value.email.trim()) {
                errors.email = 'Email là bắt buộc';
            } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(registerForm.value.email)) {
                errors.email = 'Email không hợp lệ';
            }
            
            formErrors.value.register = errors;
            return Object.keys(errors).length === 0;
        };
        
        const validateFoodForm = () => {
            const errors = {};
            if (!foodForm.value.name.trim()) {
                errors.name = 'Tên món ăn là bắt buộc';
            }
            if (!foodForm.value.price || foodForm.value.price <= 0) {
                errors.price = 'Giá phải lớn hơn 0';
            }
            if (foodForm.value.imageUrl && !/^https?:\/\/.+/.test(foodForm.value.imageUrl)) {
                errors.imageUrl = 'URL hình ảnh không hợp lệ';
            }
            formErrors.value.food = errors;
            return Object.keys(errors).length === 0;
        };
        
        const validateComboForm = () => {
            const errors = {};
            if (!comboForm.value.name.trim()) {
                errors.name = 'Tên combo là bắt buộc';
            }
            if (!comboForm.value.price || comboForm.value.price <= 0) {
                errors.price = 'Giá phải lớn hơn 0';
            }
            if (comboForm.value.imageUrl && !/^https?:\/\/.+/.test(comboForm.value.imageUrl)) {
                errors.imageUrl = 'URL hình ảnh không hợp lệ';
            }
            formErrors.value.combo = errors;
            return Object.keys(errors).length === 0;
        };
        
        const validateProfileForm = () => {
            const errors = {};
            if (!profileForm.value.fullName.trim()) {
                errors.fullName = 'Họ tên là bắt buộc';
            }
            if (!profileForm.value.email.trim()) {
                errors.email = 'Email là bắt buộc';
            } else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(profileForm.value.email)) {
                errors.email = 'Email không hợp lệ';
            }
            if (profileForm.value.avatarUrl && !/^https?:\/\/.+/.test(profileForm.value.avatarUrl)) {
                errors.avatarUrl = 'URL avatar không hợp lệ';
            }
            formErrors.value.profile = errors;
            return Object.keys(errors).length === 0;
        };
        
        // Watch form changes to clear errors
        watch(() => loginForm.value.username, () => {
            if (formErrors.value.login.username) delete formErrors.value.login.username;
        });
        watch(() => loginForm.value.password, () => {
            if (formErrors.value.login.password) delete formErrors.value.login.password;
        });
        
        watch(() => registerForm.value.username, () => {
            if (formErrors.value.register.username) delete formErrors.value.register.username;
        });
        watch(() => registerForm.value.password, () => {
            if (formErrors.value.register.password) delete formErrors.value.register.password;
        });
        watch(() => registerForm.value.fullName, () => {
            if (formErrors.value.register.fullName) delete formErrors.value.register.fullName;
        });
        watch(() => registerForm.value.email, () => {
            if (formErrors.value.register.email) delete formErrors.value.register.email;
        });

        // Computed
        const cartCount = computed(() => {
            return cart.value.reduce((sum, item) => sum + item.quantity, 0);
        });

        const cartTotal = computed(() => {
            return cart.value.reduce((sum, item) => {
                const price = typeof item.price === 'string' ? parseFloat(item.price) : (item.price || 0);
                const quantity = typeof item.quantity === 'string' ? parseInt(item.quantity) : (item.quantity || 1);
                return sum + (price * quantity);
            }, 0);
        });

        const filteredFoods = computed(() => {
            let result = foods.value;
            
            if (selectedType.value) {
                result = result.filter(f => f.foodTypeId == selectedType.value);
            }
            
            if (searchQuery.value) {
                const query = searchQuery.value.toLowerCase();
                result = result.filter(f => 
                    f.name.toLowerCase().includes(query) || 
                    (f.description || '').toLowerCase().includes(query)
                );
            }
            
            return result;
        });

        // Methods
        function showToast(message, type = '') {
            toast.value = { show: true, message, type };
            setTimeout(() => {
                toast.value.show = false;
            }, 3000);
        }

        async function checkAuth() {
            // Đọc lại token từ localStorage để đảm bảo đồng bộ
            apiService.token = localStorage.getItem('token');
            if (apiService.token) {
                try {
                    user.value = await apiService.getMe();
                    // Load profile form với user data
                    if (user.value) {
                        profileForm.value = {
                            fullName: user.value.fullName || '',
                            email: user.value.email || '',
                            avatarUrl: user.value.avatarUrl || ''
                        };
                    }
                } catch (err) {
                    console.error('Auth check failed:', err);
                    if (err.status === 401) {
                        // Token không hợp lệ, xóa và đăng xuất
                        apiService.token = null;
                        localStorage.removeItem('token');
                        user.value = null;
                    }
                }
            }
        }

        async function handleLogin() {
            if (!validateLoginForm()) {
                showToast('Vui lòng kiểm tra lại thông tin đăng nhập', 'error');
                return;
            }
            
            loading.value = true;
            error.value = '';
            try {
                const result = await apiService.login(loginForm.value);
                console.log('Login result:', result);
                
                // Đảm bảo token được cập nhật
                apiService.token = result.token || localStorage.getItem('token');
                
                // Nếu response có user info, dùng luôn
                if (result.user) {
                    user.value = result.user;
                    console.log('User set from login response:', user.value);
                    // Load orders và admin data nếu cần
                    if (user.value.role === 'Admin') {
                        await loadAdminUsers();
                        await loadAdminOrders();
                    } else {
                        await loadMyOrders();
                    }
                } else {
                    // Chờ một chút để token được lưu, rồi gọi checkAuth
                    await new Promise(resolve => setTimeout(resolve, 100));
                    await checkAuth();
                    if (user.value) {
                        if (user.value.role === 'Admin') {
                            await loadAdminUsers();
                            await loadAdminOrders();
                        } else {
                            await loadMyOrders();
                        }
                    }
                }
                
                showLogin.value = false;
                loginForm.value = { username: '', password: '' };
                showToast('Đăng nhập thành công!', 'success');
            } catch (err) {
                console.error('Login error:', err);
                error.value = err.message || 'Sai tên đăng nhập hoặc mật khẩu!';
                showToast(err.message || 'Đăng nhập thất bại!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function handleRegister() {
            console.log('handleRegister called', registerForm.value);
            
            if (!validateRegisterForm()) {
                console.log('Validation failed:', formErrors.value.register);
                const errorMessages = Object.values(formErrors.value.register).join(', ');
                showToast(`Vui lòng kiểm tra lại: ${errorMessages}`, 'error');
                return;
            }
            
            console.log('Validation passed, calling API...');
            loading.value = true;
            error.value = '';
            try {
                const result = await apiService.register(registerForm.value);
                console.log('Register success:', result);
                showRegister.value = false;
                showToast('Đăng ký thành công! Vui lòng đăng nhập.', 'success');
                registerForm.value = { username: '', password: '', fullName: '', email: '' };
                formErrors.value.register = {};
                setTimeout(() => {
                    showLogin.value = true;
                }, 1000);
            } catch (err) {
                console.error('Register error:', err);
                const errorMsg = err.message || err.response?.data?.message || 'Đăng ký thất bại!';
                error.value = errorMsg;
                showToast(errorMsg, 'error');
            } finally {
                loading.value = false;
            }
        }

        function handleLogout() {
            apiService.token = null;
            localStorage.removeItem('token');
            user.value = null;
            showToast('Đã đăng xuất!', 'success');
            currentView.value = 'home';
        }

        async function loadFoods() {
            loading.value = true;
            try {
                foods.value = await apiService.getFoods();
            } catch (err) {
                showToast('Không thể tải menu!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function loadFoodTypes() {
            try {
                foodTypes.value = await apiService.getFoodTypes();
            } catch (err) {
                console.error('Failed to load food types:', err);
            }
        }

        async function handleSearch() {
            if (searchQuery.value) {
                loading.value = true;
                try {
                    const results = await apiService.searchFoods(searchQuery.value);
                    // Merge search results with current foods to maintain foodType data
                    const foodMap = new Map(foods.value.map(f => [f.id, f]));
                    results.forEach(f => {
                        if (foodMap.has(f.id)) {
                            Object.assign(foodMap.get(f.id), f);
                        } else {
                            foodMap.set(f.id, f);
                        }
                    });
                    foods.value = Array.from(foodMap.values());
                } catch (err) {
                    showToast('Tìm kiếm thất bại!', 'error');
                } finally {
                    loading.value = false;
                }
            } else {
                loadFoods();
            }
        }

        function filterFoods() {
            // Filtering is handled by computed property
        }

        function addToCart(food) {
            const existing = cart.value.find(item => item.foodId === food.id);
            if (existing) {
                existing.quantity++;
            } else {
                cart.value.push({
                    foodId: food.id,
                    name: food.name,
                    price: food.price,
                    quantity: 1,
                    imageUrl: food.imageUrl || null,
                    isCombo: false
                });
            }
            saveCart();
            showToast('Đã thêm vào giỏ hàng!', 'success');
        }

        function updateQuantity(foodId, delta) {
            const item = cart.value.find(item => item.foodId == foodId); // Use == instead of === to handle type coercion
            if (item) {
                item.quantity += delta;
                if (item.quantity <= 0) {
                    removeFromCart(foodId);
                    return;
                }
                saveCart();
            }
        }

        function removeFromCart(foodId) {
            cart.value = cart.value.filter(item => item.foodId != foodId); // Use != instead of !== to handle type coercion
            saveCart();
        }

        function saveCart() {
            localStorage.setItem('cart', JSON.stringify(cart.value));
        }

        // Old checkout function removed - using async version below

        function editFood(food) {
            editingFood.value = food;
            foodForm.value = {
                name: food.name,
                description: food.description || '',
                price: food.price,
                foodTypeId: food.foodTypeId,
                imageUrl: food.imageUrl || ''
            };
        }

        function closeFoodModal() {
            showAddFood.value = false;
            editingFood.value = null;
            foodForm.value = { name: '', description: '', price: 0, foodTypeId: null, imageUrl: '' };
            error.value = '';
        }

        async function saveFood() {
            if (!validateFoodForm()) {
                showToast('Vui lòng kiểm tra lại thông tin món ăn', 'error');
                return;
            }
            
            loading.value = true;
            error.value = '';
            try {
                if (editingFood.value) {
                    await apiService.updateFood(editingFood.value.id, foodForm.value);
                    showToast('Cập nhật món ăn thành công!', 'success');
                } else {
                    await apiService.createFood(foodForm.value);
                    showToast('Thêm món ăn thành công!', 'success');
                }
                await loadFoods();
                closeFoodModal();
            } catch (err) {
                error.value = err.message || 'Lỗi khi lưu món ăn!';
            } finally {
                loading.value = false;
            }
        }

        async function deleteFood(id) {
            if (!confirm('Bạn có chắc muốn xóa món ăn này?')) {
                return;
            }
            loading.value = true;
            try {
                await apiService.deleteFood(id);
                showToast('Xóa món ăn thành công!', 'success');
                await loadFoods();
            } catch (err) {
                showToast(err.message || 'Lỗi khi xóa món ăn!', 'error');
            } finally {
                loading.value = false;
            }
        }

        function formatPrice(price) {
            if (price == null || isNaN(price) || price === '') {
                return '0 ₫';
            }
            const numPrice = typeof price === 'string' ? parseFloat(price) : price;
            if (isNaN(numPrice)) {
                return '0 ₫';
            }
            return new Intl.NumberFormat('vi-VN', {
                style: 'currency',
                currency: 'VND'
            }).format(numPrice);
        }

        function getFoodEmoji(type) {
            const emojis = {
                'Burger': '🍔',
                'Drink': '🥤',
                'Side dishes': '🍟',
                'Chicken': '🍗',
                'Spaghetti': '🍝'
            };
            return emojis[type] || '🍽️';
        }

        function getFoodTypeById(id) {
            const food = foods.value.find(f => f.id === id);
            return food?.foodType?.name || '';
        }

        // Combo functions
        async function loadCombos() {
            loading.value = true;
            try {
                combos.value = await apiService.getCombos();
            } catch (err) {
                showToast('Không thể tải combo!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function viewComboDetail(combo) {
            try {
                const detail = await apiService.getCombo(combo.id);
                // API có thể trả về { combo, items }, nên cần extract combo object
                if (detail.combo) {
                    selectedCombo.value = detail.combo;
                } else {
                    // Nếu API trả về combo trực tiếp
                    selectedCombo.value = detail;
                }
            } catch (err) {
                // Nếu lỗi, dùng combo hiện tại
                selectedCombo.value = combo;
            }
        }

        function addComboToCart(combo) {
            // Ensure price is a number
            const price = typeof combo.price === 'string' ? parseFloat(combo.price) : (combo.price || 0);
            
            // Check if combo already exists in cart
            const existing = cart.value.find(item => item.foodId == -combo.id);
            if (existing) {
                existing.quantity++;
            } else {
                // Add combo as a single item
                cart.value.push({
                    foodId: -combo.id, // Negative ID to indicate it's a combo
                    name: combo.name || 'Combo',
                    price: price,
                    quantity: 1,
                    isCombo: true,
                    imageUrl: combo.imageUrl || null
                });
            }
            saveCart();
            showToast('Đã thêm combo vào giỏ hàng!', 'success');
            selectedCombo.value = null;
        }

        // Advanced search
        async function handleAdvancedSearch() {
            loading.value = true;
            try {
                foods.value = await apiService.advancedSearch(advancedSearch.value);
                showAdvancedSearch.value = false;
            } catch (err) {
                showToast('Tìm kiếm thất bại!', 'error');
            } finally {
                loading.value = false;
            }
        }

        function resetAdvancedSearch() {
            advancedSearch.value = { name: '', minPrice: null, maxPrice: null, foodTypeId: null, description: '' };
            loadFoods();
        }

        // Profile functions
        async function updateProfile() {
            if (!validateProfileForm()) {
                showToast('Vui lòng kiểm tra lại thông tin', 'error');
                return;
            }
            
            loading.value = true;
            error.value = '';
            try {
                await apiService.updateProfile(profileForm.value);
                await checkAuth();
                showToast('Cập nhật thông tin thành công!', 'success');
            } catch (err) {
                error.value = err.message || 'Cập nhật thất bại!';
            } finally {
                loading.value = false;
            }
        }

        // Order functions
        async function loadMyOrders() {
            if (!user.value) return;
            loading.value = true;
            try {
                const orders = await apiService.getMyOrders();
                myOrders.value = orders;
                for (const order of orders) {
                    // Không khởi tạo timer cho đơn hàng đã giao
                    if (order.status === 'Delivered') {
                        continue;
                    }
                    
                    if ((order.status === 'Preparing' || order.status === 'Delivering') && !orderTimers.value[order.id]) {
                        try {
                            const orderDetail = await apiService.getOrder(order.id);
                            const items = orderDetail.items || [];

                            let preparingTime = 0;
                            items.forEach(item => {
                                const isFood = foods.value.find(f => f.id === item.foodItemId);
                                const isCombo = !isFood && combos.value.find(c => c.id === item.foodItemId);
                                
                                if (isCombo) {
                                    preparingTime += item.quantity * 20; // 20s mỗi combo
                                } else {
                                    preparingTime += item.quantity * 10; // 10s mỗi món
                                }
                            });
                            
                            const createdAt = new Date(order.createdAt);
                            const now = new Date();
                            const elapsed = Math.floor((now - createdAt) / 1000); // seconds
                            
                            if (order.status === 'Preparing') {
                                const remaining = Math.max(0, preparingTime - elapsed);
                                
                                if (remaining > 0) {
                                    orderTimers.value[order.id] = {
                                        remaining: remaining,
                                        status: 'Preparing',
                                        totalPreparing: preparingTime,
                                        deliveringTime: 30
                                    };
                                    startOrderTimer(order.id);
                                } else {
                                    // Đã hết thời gian chuẩn bị, chuyển sang đang giao
                                    // Cập nhật status trên server
                                    try {
                                        await apiService.updateMyOrderStatus(order.id, 'Delivering');
                                        order.status = 'Delivering';
                                        orderTimers.value[order.id] = {
                                            remaining: 30,
                                            status: 'Delivering',
                                            deliveringTime: 30
                                        };
                                        startOrderTimer(order.id);
                                    } catch (err) {
                                        console.error('Error updating order status:', err);
                                    }
                                }
                            } else if (order.status === 'Delivering') {
                                // Tính thời gian còn lại cho giai đoạn giao hàng
                                // Thời gian đã trôi qua từ khi order được tạo
                                // Nếu đã trôi qua hết thời gian preparing, thì tính thời gian còn lại cho delivering
                                const deliveringTime = 30;
                                const timeSpentInDelivering = Math.max(0, elapsed - preparingTime);
                                const remaining = Math.max(0, deliveringTime - timeSpentInDelivering);
                                
                                if (remaining > 0) {
                                    // Vẫn còn thời gian giao
                                    orderTimers.value[order.id] = {
                                        remaining: remaining,
                                        status: 'Delivering',
                                        deliveringTime: 30
                                    };
                                    startOrderTimer(order.id);
                                } else {
                                    // Đã hết thời gian giao, chuyển sang đã giao và cập nhật trên server
                                    try {
                                        await apiService.updateMyOrderStatus(order.id, 'Delivered');
                                        order.status = 'Delivered';
                                        // Không khởi tạo timer cho đơn hàng đã giao
                                    } catch (err) {
                                        console.error('Error updating order status:', err);
                                    }
                                }
                            }
                        } catch (err) {
                            console.error('Error loading order detail:', err);
                        }
                    }
                }
            } catch (err) {
                showToast('Không thể tải đơn hàng!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function viewOrderDetail(id) {
            try {
                const response = await apiService.getOrder(id);
                // API trả về { order, items }
                const order = response.order || response;
                const items = response.items || order.items || [];
                
                // Load thông tin chi tiết món ăn cho từng item
                const itemsWithNames = items.map((item) => {
                    // Tìm món ăn hoặc combo
                    let food = foods.value.find(f => f.id === item.foodItemId);
                    let combo = null;
                    if (!food) {
                        combo = combos.value.find(c => c.id === item.foodItemId);
                    }
                    
                    return {
                        ...item,
                        name: food ? food.name : (combo ? combo.name : `Món #${item.foodItemId}`),
                        isCombo: !!combo
                    };
                });
                
                // Gộp order và items lại
                selectedOrder.value = {
                    ...order,
                    items: itemsWithNames
                };
            } catch (err) {
                showToast('Không thể tải chi tiết đơn hàng!', 'error');
            }
        }

        async function checkout() {
            if (!user.value) {
                showToast('Vui lòng đăng nhập để đặt hàng!', 'error');
                showLogin.value = true;
                return;
            }
            if (cart.value.length === 0) {
                showToast('Giỏ hàng trống!', 'error');
                return;
            }

            // Xác nhận đặt hàng
            if (!confirm('Bạn có chắc muốn đặt hàng không?')) {
                return;
            }

            // Tính toán thời gian chuẩn bị từ cart trước khi tạo order
            let preparingTime = 0;
            cart.value.forEach(item => {
                if (item.isCombo) {
                    preparingTime += item.quantity * 20; // 20 giây mỗi combo
                } else {
                    preparingTime += item.quantity * 10; // 10 giây mỗi món
                }
            });
            
            loading.value = true;
            try {
                // Gửi tất cả items
                // Combo có foodId âm, nhưng backend cần foodItemId dương
                // Ta sẽ dùng combo.id (dương) thay vì -combo.id
                const orderData = {
                    total: cartTotal.value,
                    items: cart.value.map(item => ({
                        foodItemId: item.isCombo ? Math.abs(item.foodId) : item.foodId,
                        quantity: item.quantity,
                        unitPrice: item.price
                    }))
                };
                const newOrder = await apiService.createOrder(orderData);
                
                // Khởi tạo timer cho đơn hàng mới
                if (newOrder && newOrder.id) {
                    orderTimers.value[newOrder.id] = {
                        remaining: preparingTime,
                        status: 'Preparing',
                        totalPreparing: preparingTime,
                        deliveringTime: 30
                    };
                    startOrderTimer(newOrder.id);
                    
                    // Thêm order vào myOrders ngay lập tức với trạng thái Preparing
                    const orderWithStatus = {
                        ...newOrder,
                        status: 'Preparing'
                    };
                    myOrders.value.unshift(orderWithStatus);
                }
                
                cart.value = [];
                saveCart();
                showToast('Đặt hàng thành công!', 'success');
                currentView.value = 'orders';
                // Không cần loadMyOrders nữa vì đã thêm vào myOrders
            } catch (err) {
                showToast(err.message || 'Đặt hàng thất bại!', 'error');
            } finally {
                loading.value = false;
            }
        }

        function startOrderTimer(orderId) {
            // Kiểm tra xem timer đã tồn tại chưa
            if (orderTimers.value[orderId] && orderTimers.value[orderId].intervalId) {
                clearInterval(orderTimers.value[orderId].intervalId);
            }
            
            const timer = setInterval(async () => {
                if (!orderTimers.value[orderId]) {
                    clearInterval(timer);
                    return;
                }
                
                const orderTimer = orderTimers.value[orderId];
                
                if (orderTimer.remaining > 0) {
                    orderTimer.remaining--;
                } else {
                    // Chuyển trạng thái và cập nhật trên server
                    if (orderTimer.status === 'Preparing') {
                        // Chuyển sang Đang giao
                        try {
                            await apiService.updateMyOrderStatus(orderId, 'Delivering');
                            orderTimer.status = 'Delivering';
                            orderTimer.remaining = orderTimer.deliveringTime;
                            // Cập nhật trạng thái trong myOrders
                            const order = myOrders.value.find(o => o.id === orderId);
                            if (order) {
                                order.status = 'Delivering';
                            }
                        } catch (err) {
                            console.error('Error updating order status to Delivering:', err);
                        }
                    } else if (orderTimer.status === 'Delivering') {
                        // Chuyển sang Đã giao và cập nhật trên server
                        try {
                            await apiService.updateMyOrderStatus(orderId, 'Delivered');
                            orderTimer.status = 'Delivered';
                            orderTimer.remaining = 0;
                            // Cập nhật trạng thái trong myOrders
                            const order = myOrders.value.find(o => o.id === orderId);
                            if (order) {
                                order.status = 'Delivered';
                            }
                            clearInterval(timer);
                            delete orderTimers.value[orderId];
                            return;
                        } catch (err) {
                            console.error('Error updating order status to Delivered:', err);
                        }
                    }
                }
            }, 1000);
            
            // Lưu interval ID để có thể clear sau
            if (orderTimers.value[orderId]) {
                orderTimers.value[orderId].intervalId = timer;
            }
        }

        function formatTimer(seconds) {
            if (seconds <= 0) return '00:00';
            const mins = Math.floor(seconds / 60);
            const secs = seconds % 60;
            return `${String(mins).padStart(2, '0')}:${String(secs).padStart(2, '0')}`;
        }

        function getOrderTimer(orderId) {
            return orderTimers.value[orderId] || null;
        }

        function getStatusText(status) {
            const statusMap = {
                'Pending': 'Chưa giao',
                'Preparing': 'Đang chuẩn bị',
                'Delivering': 'Đang giao',
                'Delivered': 'Đã giao'
            };
            return statusMap[status] || status;
        }

        function formatDate(date) {
            if (!date) return '';
            const d = new Date(date);
            return d.toLocaleDateString('vi-VN') + ' ' + d.toLocaleTimeString('vi-VN');
        }

        // Admin functions
        async function loadAdminUsers() {
            loading.value = true;
            try {
                adminUsers.value = await apiService.getAdminUsers();
            } catch (err) {
                showToast('Không thể tải danh sách người dùng!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function loadAdminOrders() {
            loading.value = true;
            try {
                adminOrders.value = await apiService.getAdminOrders(orderStatusFilter.value);
            } catch (err) {
                showToast('Không thể tải danh sách đơn hàng!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function updateOrderStatus(orderId, status) {
            try {
                await apiService.updateOrderStatus(orderId, status);
                showToast('Cập nhật trạng thái thành công!', 'success');
                await loadAdminOrders();
            } catch (err) {
                showToast('Cập nhật thất bại!', 'error');
            }
        }

        async function deleteOrder(id) {
            if (!confirm('Bạn có chắc muốn xóa đơn hàng này?')) {
                return;
            }
            loading.value = true;
            try {
                await apiService.deleteOrder(id);
                showToast('Xóa đơn hàng thành công!', 'success');
                // Xóa timer nếu có
                if (orderTimers.value[id]) {
                    if (orderTimers.value[id].intervalId) {
                        clearInterval(orderTimers.value[id].intervalId);
                    }
                    delete orderTimers.value[id];
                }
                // Xóa khỏi danh sách
                adminOrders.value = adminOrders.value.filter(o => o.id !== id);
                myOrders.value = myOrders.value.filter(o => o.id !== id);
            } catch (err) {
                showToast(err.message || 'Xóa đơn hàng thất bại!', 'error');
            } finally {
                loading.value = false;
            }
        }

        async function deleteOldOrders() {
            if (!confirm('Bạn có chắc muốn xóa tất cả đơn hàng đã giao và cũ hơn 7 ngày?')) {
                return;
            }
            loading.value = true;
            try {
                const now = new Date();
                const sevenDaysAgo = new Date(now.getTime() - 7 * 24 * 60 * 60 * 1000);
                
                // Lọc các đơn hàng đã giao và cũ hơn 7 ngày
                const oldOrders = adminOrders.value.filter(order => {
                    if (order.status !== 'Delivered') return false;
                    const orderDate = new Date(order.createdAt);
                    return orderDate < sevenDaysAgo;
                });
                
                if (oldOrders.length === 0) {
                    showToast('Không có đơn hàng cũ nào để xóa!', 'success');
                    loading.value = false;
                    return;
                }
                
                // Xóa từng đơn hàng
                let deletedCount = 0;
                for (const order of oldOrders) {
                    try {
                        await apiService.deleteOrder(order.id);
                        // Xóa timer nếu có
                        if (orderTimers.value[order.id]) {
                            if (orderTimers.value[order.id].intervalId) {
                                clearInterval(orderTimers.value[order.id].intervalId);
                            }
                            delete orderTimers.value[order.id];
                        }
                        deletedCount++;
                    } catch (err) {
                        console.error(`Error deleting order ${order.id}:`, err);
                    }
                }
                
                showToast(`Đã xóa ${deletedCount} đơn hàng cũ!`, 'success');
                await loadAdminOrders();
            } catch (err) {
                showToast('Xóa đơn hàng cũ thất bại!', 'error');
            } finally {
                loading.value = false;
            }
        }

        function editUser(u) {
            editingUser.value = u;
            userForm.value = {
                fullName: u.fullName || '',
                email: u.email || ''
            };
        }

        async function saveUser() {
            loading.value = true;
            error.value = '';
            try {
                await apiService.updateUser(editingUser.value.id, userForm.value);
                showToast('Cập nhật người dùng thành công!', 'success');
                await loadAdminUsers();
                editingUser.value = null;
            } catch (err) {
                error.value = err.message || 'Lỗi khi cập nhật!';
            } finally {
                loading.value = false;
            }
        }

        async function deleteUser(id) {
            if (!confirm('Bạn có chắc muốn xóa người dùng này?')) return;
            loading.value = true;
            try {
                await apiService.deleteUser(id);
                showToast('Xóa người dùng thành công!', 'success');
                await loadAdminUsers();
            } catch (err) {
                showToast(err.message || 'Lỗi khi xóa!', 'error');
            } finally {
                loading.value = false;
            }
        }

        function editCombo(combo) {
            editingCombo.value = combo;
            comboForm.value = {
                name: combo.name,
                description: combo.description || '',
                price: combo.price,
                imageUrl: combo.imageUrl || ''
            };
        }

        function closeComboModal() {
            showAddCombo.value = false;
            editingCombo.value = null;
            comboForm.value = { name: '', description: '', price: 0, imageUrl: '' };
            error.value = '';
        }

        async function saveCombo() {
            if (!validateComboForm()) {
                showToast('Vui lòng kiểm tra lại thông tin combo', 'error');
                return;
            }
            
            loading.value = true;
            error.value = '';
            try {
                if (editingCombo.value) {
                    await apiService.updateCombo(editingCombo.value.id, comboForm.value);
                    showToast('Cập nhật combo thành công!', 'success');
                } else {
                    await apiService.createCombo(comboForm.value);
                    showToast('Thêm combo thành công!', 'success');
                }
                await loadCombos();
                closeComboModal();
            } catch (err) {
                error.value = err.message || 'Lỗi khi lưu combo!';
            } finally {
                loading.value = false;
            }
        }

        async function deleteCombo(id) {
            if (!confirm('Bạn có chắc muốn xóa combo này?')) return;
            loading.value = true;
            try {
                await apiService.deleteCombo(id);
                showToast('Xóa combo thành công!', 'success');
                await loadCombos();
            } catch (err) {
                showToast(err.message || 'Lỗi khi xóa!', 'error');
            } finally {
                loading.value = false;
            }
        }

        // Lifecycle Hooks
        let clickOutsideHandler = null;
        
        onMounted(async () => {
            console.log('App mounted - initializing...');
            
            // Initialize data
            await checkAuth();
            await loadFoods();
            await loadFoodTypes();
            await loadCombos();
            
            if (user.value) {
                await loadMyOrders();
                if (user.value.role === 'Admin') {
                    await loadAdminUsers();
                    await loadAdminOrders();
                }
            }
            
            // Setup click outside handler for dropdowns
            clickOutsideHandler = (e) => {
                const userWrapper = document.querySelector('.user-info-wrapper');
                if (userWrapper && !userWrapper.contains(e.target)) {
                    showUserDropdown.value = false;
                }
                
                const cartWrapper = document.querySelector('.cart-wrapper');
                if (cartWrapper && !cartWrapper.contains(e.target)) {
                    showCartDropdown.value = false;
                }
            };
            document.addEventListener('click', clickOutsideHandler);
            
            // Setup periodic order status updates if user is logged in
            if (user.value) {
                const orderUpdateInterval = setInterval(async () => {
                    if (user.value) {
                        await loadMyOrders();
                        if (user.value.role === 'Admin') {
                            await loadAdminOrders();
                        }
                    } else {
                        clearInterval(orderUpdateInterval);
                    }
                }, 30000); // Update every 30 seconds
                
                // Store interval ID for cleanup
                window.orderUpdateInterval = orderUpdateInterval;
            }
            
            console.log('App initialization complete');
        });
        
        onBeforeUnmount(() => {
            console.log('App unmounting - cleaning up...');
            
            // Remove event listeners
            if (clickOutsideHandler) {
                document.removeEventListener('click', clickOutsideHandler);
            }
            
            // Clear intervals
            if (window.orderUpdateInterval) {
                clearInterval(window.orderUpdateInterval);
            }
            
            // Clear any pending timeouts
            if (window.orderTimers) {
                Object.values(window.orderTimers).forEach(timer => {
                    if (timer.interval) clearInterval(timer.interval);
                });
            }
            
            console.log('Cleanup complete');
        });

        return {
            // State
            currentView,
            loading,
            error,
            user,
            foods,
            foodTypes,
            combos,
            cart,
            searchQuery,
            selectedType,
            myOrders,
            adminUsers,
            adminOrders,
            selectedCombo,
            selectedOrder,
            adminTab,
            orderStatusFilter,
            showCartDropdown,
            showUserDropdown,
            showLogin,
            showRegister,
            showAddFood,
            showAddCombo,
            showAdvancedSearch,
            editingFood,
            editingCombo,
            editingUser,
            loginForm,
            registerForm,
            foodForm,
            comboForm,
            userForm,
            profileForm,
            advancedSearch,
            toast,
            formErrors,
            // Computed
            cartCount,
            cartTotal,
            filteredFoods,
            // Methods
            handleLogin,
            handleRegister,
            handleLogout,
            handleSearch,
            handleAdvancedSearch,
            resetAdvancedSearch,
            filterFoods,
            addToCart,
            updateQuantity,
            removeFromCart,
            checkout,
            editFood,
            closeFoodModal,
            saveFood,
            deleteFood,
            loadCombos,
            viewComboDetail,
            addComboToCart,
            editCombo,
            closeComboModal,
            saveCombo,
            deleteCombo,
            updateProfile,
            loadMyOrders,
            viewOrderDetail,
            getStatusText,
            formatDate,
            loadAdminUsers,
            loadAdminOrders,
            updateOrderStatus,
            deleteOrder,
            deleteOldOrders,
            editUser,
            saveUser,
            deleteUser,
            formatPrice,
            getFoodEmoji,
            getFoodTypeById,
            formatTimer,
            getOrderTimer
        };
    }
}).mount('#app');
        console.log('Vue app mounted successfully!');
    }
    
    // Start initialization
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', initVue);
    } else {
        initVue();
    }
})(); // End of Vue check
