﻿﻿﻿﻿﻿// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Google Maps API callback
window.initGoogleMaps = function () {
    console.log('Google Maps API loaded successfully');
    window.googleMapsLoaded = true;
};

var deliveryMarker = null;
var deliveryMap = null;
(function () {
    // Sayfa tamamen yüklendiğinde çalışması için
    window.addEventListener('DOMContentLoaded', function () {
        var addressBtn = document.getElementById('location-search-button');
        var addressSearchInput = document.getElementById('address-search-input');
        var addressSearchResults = document.getElementById('address-search-results');
        var clearAddressBtn = document.getElementById('clear-address-input');
        var findLocationBtn = document.getElementById('find-location-btn');

        // Çarpı (X) ile Adresi Temizle
        if (clearAddressBtn) {
            clearAddressBtn.addEventListener('click', function () {
                addressSearchInput.value = '';
                this.style.display = 'none';
                addressSearchResults.style.display = 'none';
                if (findLocationBtn) findLocationBtn.style.display = 'flex';
                addressSearchInput.focus();
            });
        }

        // Input değişiminde X butonunu göster/gizle
        if (addressSearchInput) {
            addressSearchInput.addEventListener('input', function () {
                if (this.value.length > 0) {
                    if (clearAddressBtn) clearAddressBtn.style.display = 'block';
                    if (findLocationBtn) findLocationBtn.style.display = 'none';
                } else {
                    if (clearAddressBtn) clearAddressBtn.style.display = 'none';
                    if (findLocationBtn) findLocationBtn.style.display = 'flex';
                }
            });
        }

        window.foundLocationData = {}; // Global hale getirildi

        // Navbar Güncelleme Yardımcı Fonksiyonu
        function updateNavbarAddress(address) {
            var addressHeader = document.getElementById('navbar-address-label');
            var addressText = document.getElementById('navbar-address-text');

            if (addressHeader) {
                addressHeader.innerText = "Teslimat Adresi";
            }

            if (addressText) {
                // Varsayılan metni tamamen temizle ve sadece yeni adresi yaz
                addressText.innerText = ' ' + address;
            }
        }

        // SAYFA YÜKLENDİĞİNDE KAYITLI ADRESİ GETİR
        var savedAddressData = localStorage.getItem('selectedAddressData');
        if (savedAddressData) {
            try {
                window.foundLocationData = JSON.parse(savedAddressData);
                if (window.foundLocationData && window.foundLocationData.fullAddress) {
                    updateNavbarAddress(window.foundLocationData.fullAddress);
                }
            } catch (e) {
                console.error('Kayıtlı adres verisi okunurken hata:', e);
            }
        }

        var map = null; // Harita instance'ı
        var marker = null; // Marker instance'ı

        function ensureGoogleMapsReady(callback) {
            if (window.google && window.google.maps) {
                callback();
                return;
            }
            var interval = setInterval(function () {
                if (window.google && window.google.maps) {
                    clearInterval(interval);
                    callback();
                }
            }, 50);
        }

        // Detaylı Adres Formatı Oluşturma Fonksiyonu
        function formatDetailedAddress(addressData) {
            var parts = [];

            // Mahalle
            if (addressData.neighbourhood) {
                parts.push(addressData.neighbourhood);
            }

            // Konut/Residential (Siteler, Konutlar vb)
            if (addressData.residential) {
                parts.push(addressData.residential);
            }

            // Blok/Bina Numarası - multiple fields checked
            if (addressData.house_number) {
                parts.push(addressData.house_number);
            } else if (addressData.building) {
                parts.push(addressData.building);
            } else if (addressData.block) {
                parts.push(addressData.block);
            }

            // Posta Kodu
            if (addressData.postcode) {
                parts.push(addressData.postcode);
            }

            // İl/State
            if (addressData.state) {
                parts.push(addressData.state);
            }

            // Şehir/Bölge (Suburb, City)
            if (addressData.suburb) {
                parts.push(addressData.suburb);
            } else if (addressData.city) {
                parts.push(addressData.city);
            } else if (addressData.town) {
                parts.push(addressData.town);
            }

            return parts.join(', ');
        }

        if (findLocationBtn) {
            findLocationBtn.addEventListener('click', function () {
                findLocationBtn.disabled = true;
                findLocationBtn.innerHTML = '<span>🔄 Konum alınıyor...</span>';

                if (navigator.geolocation) {
                    navigator.geolocation.getCurrentPosition(
                        function (position) {
                            var lat = position.coords.latitude;
                            var lon = position.coords.longitude;

                            // Google Geocoding API ile reverse geocode
                            fetch('/Home/ReverseGeocodeGoogle?lat=' + lat + '&lon=' + lon)
                                .then(res => res.json())
                                .then(data => {
                                    var detailedAddress = '';
                                    if (data && data.success) {
                                        detailedAddress = data.detailedAddress || data.formattedAddress || '';
                                    } else {
                                        detailedAddress = data && data.message ? data.message : 'Adres bulunamadı. Lütfen manuel yazınız.';
                                        console.error('Google ReverseGeocode hata:', data && data.detail ? data.detail : data);
                                    }

                                    // Seçilen adresi göster ve input'a yazıkaldı
                                    addressSearchInput.value = detailedAddress;
                                    addressSearchResults.style.display = 'none';
                                    var saveBtn = document.getElementById('save-address-btn');
                                    if (saveBtn) saveBtn.disabled = false;
                                    if (clearAddressBtn) clearAddressBtn.style.display = 'block';
                                    if (findLocationBtn) findLocationBtn.style.display = 'none';

                                    // Bulunan adresi kaydet
                                    foundLocationData = {
                                        lat,
                                        lon,
                                        fullAddress: detailedAddress,
                                        neighborhood: data.neighborhood,
                                        street: data.street || data.route,
                                        streetNumber: data.streetNumber,
                                        avenue: data.avenue,
                                        district: data.district,
                                        province: data.province
                                    };
                                })
                                .catch(err => {
                                    alert('Adres alınamadı. Lütfen manuel olarak yazınız.');
                                    console.error(err);
                                })
                                .finally(() => {
                                    findLocationBtn.style.pointerEvents = 'auto';
                                    findLocationBtn.innerHTML = '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"></path><circle cx="12" cy="10" r="3"></circle></svg> Konum Bul';
                                });
                        },
                        function (error) {
                            let errorMsg = 'Konum izni verilmedi veya hata oluştu.';
                            if (window.location.protocol !== 'https:') {
                                errorMsg += '\n\nNot: Tarayıcılar güvenlik nedeniyle sadece HTTPS (güvenli bağlantı) üzerinden konum iznine izin verir. Lütfen sitenizi HTTPS ile kullanınız.';
                            } else {
                                switch (error.code) {
                                    case error.PERMISSION_DENIED:
                                        errorMsg += '\n(Konum izni reddedildi)';
                                        break;
                                    case error.POSITION_UNAVAILABLE:
                                        errorMsg += '\n(Konum bilgisi mevcut değil)';
                                        break;
                                    case error.TIMEOUT:
                                        errorMsg += '\n(İstek zaman aşımına uğradı)';
                                        break;
                                }
                            }
                            alert(errorMsg + '\n\nLütfen manuel yazınız.');
                            console.error('Geolocation error:', error);
                            findLocationBtn.style.pointerEvents = 'auto';
                            findLocationBtn.innerHTML = '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"></path><circle cx="12" cy="10" r="3"></circle></svg> Konum Bul';
                        },
                        {
                            enableHighAccuracy: true,
                            timeout: 10000,
                            maximumAge: 0
                        }
                    );
                } else {
                    alert('Tarayıcınız konum hizmetini desteklemiyor.');
                    findLocationBtn.style.pointerEvents = 'auto';
                    findLocationBtn.innerHTML = '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z"></path><circle cx="12" cy="10" r="3"></circle></svg> Konum Bul';
                }
            });
        }

        // Harita Initialize Fonksiyonu
        function initializeMap(lat, lon) {
            var mapElement = document.getElementById('address-map');
            if (!mapElement || !window.google || !window.google.maps) return;

            if (marker) {
                marker.setMap(null);
                marker = null;
            }

            map = new google.maps.Map(mapElement, {
                center: { lat: lat, lng: lon },
                zoom: 16,
                mapTypeControl: false,
                streetViewControl: false,
                fullscreenControl: false,
                zoomControl: true
            });

            marker = new google.maps.Marker({
                position: { lat: lat, lng: lon },
                map: map,
                draggable: true
            });

            marker.addListener('dragend', function () {
                var position = marker.getPosition();
                foundLocationData.lat = position.lat();
                foundLocationData.lon = position.lng();
                updateAddressFromCoordinates(position.lat(), position.lng());
            });
        }

        // Adres Arama Fonksiyonu
        var searchTimeout;
        if (addressSearchInput) {
            addressSearchInput.addEventListener('input', function () {
                clearTimeout(searchTimeout);
                var searchTerm = this.value.trim();

                if (searchTerm.length < 3) {
                    addressSearchResults.style.display = 'none';
                    return;
                }

                searchTimeout = setTimeout(function () {
                    // Google Geocoding API üzerinden arama
                    fetch('/Home/SearchAddressGoogle?query=' + encodeURIComponent(searchTerm))
                        .then(res => res.json())
                        .then(data => {
                            if (data && data.success && data.results && data.results.length > 0) {
                                addressSearchResults.innerHTML = '';
                                data.results.forEach((item, index) => {
                                    var result = document.createElement('div');
                                    result.style.cssText = 'padding: 10px 12px; cursor: pointer; border-bottom: 1px solid #f0f0f0; transition: background 0.2s;';

                                    var n = item.neighborhood ? (item.neighborhood.toLowerCase().includes('mah') ? item.neighborhood : item.neighborhood + ' Mah.') : '';
                                    var s = item.street || item.route || item.avenue || '';
                                    var sn = item.streetNumber ? 'No: ' + item.streetNumber : '';
                                    var d = item.district || '';
                                    var p = item.province || '';

                                    var streetCombined = s;
                                    if (sn) streetCombined += (streetCombined ? ' ' : '') + sn;

                                    var regionCombined = d;
                                    if (p) regionCombined += (regionCombined ? ' / ' : '') + p;

                                    var parts = [];
                                    if (n) parts.push(n);
                                    if (streetCombined) parts.push(streetCombined);

                                    var displayAddress = parts.join(', ');
                                    if (regionCombined) {
                                        displayAddress += (displayAddress ? ', ' : '') + regionCombined;
                                    }

                                    displayAddress = displayAddress || item.detailedAddress || item.formattedAddress || '';

                                    result.innerHTML = '<div style="font-size: 13px; font-weight: 600; color: #333;">' + displayAddress + '</div>';
                                    result.onmouseover = function () { this.style.background = '#f5f5f5'; };
                                    result.onmouseout = function () { this.style.background = 'white'; };
                                    result.onclick = function () {
                                        // Seçilen adresi göster
                                        addressSearchInput.value = displayAddress;
                                        addressSearchResults.style.display = 'none';
                                    var saveBtn = document.getElementById('save-address-btn');
                                    if (saveBtn) saveBtn.disabled = false;
                                        if (clearAddressBtn) clearAddressBtn.style.display = 'block';
                                        if (findLocationBtn) findLocationBtn.style.display = 'none';

                                        // Konum bilgilerini kaydet
                                        var lat = parseFloat(item.lat);
                                        var lon = parseFloat(item.lon);

                                        foundLocationData = {
                                            lat,
                                            lon,
                                            fullAddress: displayAddress,
                                            neighborhood: item.neighborhood,
                                            street: item.street || item.route,
                                            streetNumber: item.streetNumber,
                                            avenue: item.avenue,
                                            district: item.district,
                                            province: item.province
                                        };
                                        
                                        // Haritayı seçilen adrese konumlandır ve pini taşı
                                        if (window.customAddressMap && window.customAddressMarker) {
                                            var newPos = { lat: lat, lng: lon };
                                            window.customAddressMap.setCenter(newPos);
                                            window.customAddressMap.setZoom(17);
                                            window.customAddressMarker.setPosition(newPos);
                                        }
                                    };
                                    addressSearchResults.appendChild(result);
                                });
                                addressSearchResults.style.display = 'block';
                            } else {
                                addressSearchResults.innerHTML = '<div style="padding: 10px; color: #999; font-size: 13px;">Sonuç bulunamadı</div>';
                                addressSearchResults.style.display = 'block';
                            }
                        })
                        .catch(err => {
                            console.error('Adres arama hatası detay:', err);
                            addressSearchResults.innerHTML = '<div style="padding: 10px; color: #d32f2f; font-size: 13px;">Arama sırasında bir sorun oluştu.</div>';
                            addressSearchResults.style.display = 'block';
                        });
                }, 500);
            });

            // Input dışında tıklanınca sonuçları gizle
            document.addEventListener('click', function (e) {
                if (e.target !== addressSearchInput && e.target !== addressSearchResults) {
                    addressSearchResults.style.display = 'none';
                }
            });
        }

        function updateAddressFromCoordinates(lat, lon) {
            fetch('/Home/ReverseGeocodeGoogle?lat=' + lat + '&lon=' + lon)
                .then(res => res.json())
                .then(data => {
                    if (data && data.success) {
                        var newAddress = data.detailedAddress || data.formattedAddress || '';
                        var deliveryAddressText = document.getElementById('delivery-address-text');
                        if (deliveryAddressText) {
                            deliveryAddressText.textContent = newAddress;
                        }
                        foundLocationData.fullAddress = newAddress;
                        foundLocationData.neighborhood = data.neighborhood;
                        foundLocationData.street = data.street || data.route;
                        foundLocationData.streetNumber = data.streetNumber;
                        foundLocationData.avenue = data.avenue;
                        foundLocationData.district = data.district;
                        foundLocationData.province = data.province;
                    }
                })
                .catch(err => {
                    console.error('Adres güncelleme hatası:', err);
                });
        }

        function initializeDeliveryMap(lat, lon) {
            console.log('initializeDeliveryMap called with:', lat, lon);
            console.log('window.google:', window.google);
            console.log('window.googleMapsLoaded:', window.googleMapsLoaded);

            var mapElement = document.getElementById('delivery-map');
            console.log('mapElement:', mapElement);

            if (!mapElement) {
                console.error('delivery-map element not found');
                return;
            }

            // Element görünür mü kontrol et
            var computedStyle = window.getComputedStyle(mapElement);
            console.log('mapElement visibility:', computedStyle.visibility);
            console.log('mapElement display:', computedStyle.display);
            console.log('mapElement width:', mapElement.offsetWidth, 'height:', mapElement.offsetHeight);

            // Eğer harita zaten var ise destroy et
            if (!window.googleMapsLoaded || !window.google || !window.google.maps) {
                console.error('Google Maps API not loaded yet, waiting...');
                console.error('window.google:', window.google);
                console.error('window.googleMapsLoaded:', window.googleMapsLoaded);

                // 1 saniye bekleyip tekrar dene
                setTimeout(function () {
                    console.log('Retrying initializeDeliveryMap...');
                    initializeDeliveryMap(lat, lon);
                }, 1000);
                return;
            }

            console.log('Google Maps API loaded successfully');

            if (deliveryMarker) {
                deliveryMarker.setMap(null);
                deliveryMarker = null;
            }

            console.log('Creating map...');
            var mapElement = document.getElementById('delivery-map');
            mapElement.style.width = '100%';
            mapElement.style.height = '350px';
            mapElement.style.display = 'block';

            try {
                deliveryMap = new google.maps.Map(mapElement, {
                    center: { lat: lat, lng: lon },
                    zoom: 16,
                    mapTypeControl: false,
                    streetViewControl: false,
                    fullscreenControl: false,
                    zoomControl: true
                });

                console.log('Map created successfully:', deliveryMap);

                google.maps.event.addListenerOnce(deliveryMap, 'idle', function () {
                    console.log('Map idle, triggering resize and recenter.');
                    google.maps.event.trigger(deliveryMap, 'resize');
                    deliveryMap.setCenter({ lat: lat, lng: lon });
                });

                setTimeout(function () {
                    console.log('Force resize after timeout.');
                    google.maps.event.trigger(deliveryMap, 'resize');
                    deliveryMap.setCenter({ lat: lat, lng: lon });
                }, 200);

                console.log('Creating marker...');
                deliveryMarker = new google.maps.Marker({
                    position: { lat: lat, lng: lon },
                    map: deliveryMap,
                    draggable: true,
                    title: 'Teslimat Konumu'
                });

                console.log('Marker created successfully:', deliveryMarker);

                deliveryMarker.addListener('dragend', function () {
                    var position = deliveryMarker.getPosition();
                    foundLocationData.lat = position.lat();
                    foundLocationData.lon = position.lng();

                    // Konum değiştiğinde adresi güncelle
                    updateAddressFromCoordinates(position.lat(), position.lng());
                });

            } catch (error) {
                console.error('Error creating map:', error);
            }
        }

        var addressModal = document.getElementById('address-modal-wrapper');
        var closeModal = document.getElementById('address-modal-close');

        // Mevcut Harita Modalını Aç
        if (addressBtn && addressModal) {
            addressBtn.addEventListener('click', function (e) {
                e.preventDefault();
                addressModal.style.display = 'block';
                document.body.style.overflow = 'hidden';

                // Mevcut adres varsa kutuya doldur
                if (window.foundLocationData && window.foundLocationData.fullAddress) {
                    if(addressSearchInput) addressSearchInput.value = window.foundLocationData.fullAddress;
                    if (clearAddressBtn) clearAddressBtn.style.display = 'block';
                    if (findLocationBtn) findLocationBtn.style.display = 'none';
                    
                    // Harita yüklüyse merkeze al
                    if(window.customAddressMap && window.customAddressMarker && window.foundLocationData.lat) {
                        var pos = { lat: parseFloat(window.foundLocationData.lat), lng: parseFloat(window.foundLocationData.lon) };
                        window.customAddressMap.setCenter(pos);
                        window.customAddressMarker.setPosition(pos);
                        var saveBtn = document.getElementById('save-address-btn');
                        if (saveBtn) saveBtn.disabled = false;
                    }
                } else {
                    if (findLocationBtn) findLocationBtn.style.display = 'flex';
                }
            });
        }

        // Çarpıdan kapat
        if (closeModal && addressModal) {
            closeModal.addEventListener('click', function () {
                addressModal.style.display = 'none';
                document.body.style.overflow = '';
            });
        }

        // --- ADIM 2: ADRES DETAYLARI MODALI ---
        var detailsModal = document.getElementById('address-details-modal');
        var detailsCloseBtn = document.getElementById('address-details-close');
        var detailsEditBtn = document.getElementById('details-edit-address-btn');
        var detailsSaveBtn = document.getElementById('details-save-and-continue-btn');
        var detailsAddressText = document.getElementById('details-selected-address-text');
        var detailsMiniMap = document.getElementById('details-mini-map');
        var saveAddressBtn = document.getElementById('save-address-btn');

        let miniMapInstance = null;
        let miniMapMarker = null;

        // Adresi Onayla -> Detayları Aç
        if (saveAddressBtn) {
            saveAddressBtn.addEventListener('click', function () {
                if (!window.foundLocationData || !window.foundLocationData.lat) {
                    alert('Lütfen haritadan geçerli bir konum seçiniz.');
                    return;
                }

                // Giriş yapılıp yapılmadığını kontrol et (Eğer header-login-button sayfada varsa misafirdir)
                var isGuest = document.getElementById('header-login-button') !== null;

                if (isGuest) {
                    // Sadece Adres bilgisini alıp localstorage'a kaydediyoruz, detay modalına geçmiyoruz
                    localStorage.setItem('selectedAddressData', JSON.stringify(window.foundLocationData));
                    updateNavbarAddress(window.foundLocationData.fullAddress);
                    
                    if (addressModal) addressModal.style.display = 'none';
                    document.body.style.overflow = '';

                    if (window.location.pathname.toLowerCase().includes('/menu')) {
                        window.dispatchEvent(new CustomEvent('addressFinalized', { detail: window.foundLocationData }));
                        return;
                    } else {
                        // Filtreleme için Anasayfaya yönlendir
                        const params = new URLSearchParams({
                            neighborhood: window.foundLocationData.neighborhood || '',
                            district: window.foundLocationData.district || '',
                            province: window.foundLocationData.province || ''
                        });
                        window.location.href = '/?' + params.toString();
                        return;
                    }
                }

                /* Şimdilik Adres Detay Modalı kısmını yoruma alıyoruz:
                // İlk modalı gizle, ikinciyi aç
                if (addressModal) addressModal.style.display = 'none';
                if (detailsModal) detailsModal.style.display = 'block';

                // Adres metnini yaz
                if (detailsAddressText) detailsAddressText.innerText = window.foundLocationData.fullAddress;

                // Form alanlarını doldur (daha önce girilmişse)
                var buildingNoInput = document.getElementById('details-building-no');
                var floorNoInput = document.getElementById('details-floor-no');
                var doorNoInput = document.getElementById('details-door-no');
                var companyInput = document.getElementById('details-company');
                var noteInput = document.getElementById('details-note');
                
                if(buildingNoInput) buildingNoInput.value = window.foundLocationData.buildingNo || '';
                if(floorNoInput) floorNoInput.value = window.foundLocationData.floorNo || '';
                if(doorNoInput) doorNoInput.value = window.foundLocationData.doorNo || '';
                if(companyInput) companyInput.value = window.foundLocationData.company || '';
                if(noteInput) noteInput.value = window.foundLocationData.note || '';

                // Mini haritayı başlat/güncelle
                if (!miniMapInstance && window.google && window.google.maps) {
                    miniMapInstance = new google.maps.Map(detailsMiniMap, {
                        center: { lat: parseFloat(window.foundLocationData.lat), lng: parseFloat(window.foundLocationData.lon) },
                        zoom: 16,
                        disableDefaultUI: true,
                        gestureHandling: 'none'
                    });
                    miniMapMarker = new google.maps.Marker({
                        position: { lat: parseFloat(window.foundLocationData.lat), lng: parseFloat(window.foundLocationData.lon) },
                        map: miniMapInstance,
                        icon: { url: "http://maps.google.com/mapfiles/ms/icons/red-dot.png", scaledSize: new google.maps.Size(32, 32) }
                    });
                } else if (miniMapInstance && miniMapMarker) {
                    var newPos = { lat: parseFloat(window.foundLocationData.lat), lng: parseFloat(window.foundLocationData.lon) };
                    miniMapInstance.setCenter(newPos);
                    miniMapMarker.setPosition(newPos);
                }
                */
                
                // Eğer kullanıcı giriş yapmışsa da şimdilik aynı şekilde sadece localstorage'a kaydedip geçiyoruz
                localStorage.setItem('selectedAddressData', JSON.stringify(window.foundLocationData));
                updateNavbarAddress(window.foundLocationData.fullAddress);
                
                if (addressModal) addressModal.style.display = 'none';
                document.body.style.overflow = '';

                if (window.location.pathname.toLowerCase().includes('/menu')) {
                    window.dispatchEvent(new CustomEvent('addressFinalized', { detail: window.foundLocationData }));
                    return;
                } else {
                    const params = new URLSearchParams({
                        neighborhood: window.foundLocationData.neighborhood || '',
                        district: window.foundLocationData.district || '',
                        province: window.foundLocationData.province || ''
                    });
                    window.location.href = '/?' + params.toString();
                }
            });
        }

        // Düzenle -> İlk Modala Dön
        if (detailsEditBtn) {
            detailsEditBtn.addEventListener('click', function (e) {
                e.preventDefault();
                if (detailsModal) detailsModal.style.display = 'none';
                if (addressModal) {
                    addressModal.style.display = 'block';
                    // Haritanın gri olmaması için resize
                    if (window.customAddressMap) {
                        setTimeout(() => google.maps.event.trigger(window.customAddressMap, 'resize'), 100);
                    }
                }
            });
        }

        // Adım 2 Çarpıdan kapat
        if (detailsCloseBtn) {
            detailsCloseBtn.addEventListener('click', function () {
                if (detailsModal) detailsModal.style.display = 'none';
                document.body.style.overflow = '';
            });
        }

        // Kaydet ve Devam Et
        if (detailsSaveBtn) {
            detailsSaveBtn.addEventListener('click', function () {
                const building = document.getElementById('details-building-no') ? document.getElementById('details-building-no').value.trim() : '';
                const floor = document.getElementById('details-floor-no') ? document.getElementById('details-floor-no').value.trim() : '';
                const door = document.getElementById('details-door-no') ? document.getElementById('details-door-no').value.trim() : '';
                
                if (!building || !floor || !door) {
                    alert('Lütfen Bina No, Kat ve Daire alanlarını doldurun.');
                    return;
                }

                window.foundLocationData.buildingNo = building;
                window.foundLocationData.floorNo = floor;
                window.foundLocationData.doorNo = door;
                window.foundLocationData.company = document.getElementById('details-company') ? document.getElementById('details-company').value.trim() : '';
                window.foundLocationData.note = document.getElementById('details-note') ? document.getElementById('details-note').value.trim() : '';

                localStorage.setItem('selectedAddressData', JSON.stringify(window.foundLocationData));
                updateNavbarAddress(window.foundLocationData.fullAddress);
                
                if (detailsModal) detailsModal.style.display = 'none';
                document.body.style.overflow = '';

                if (window.location.pathname.toLowerCase().includes('/menu')) {
                    window.dispatchEvent(new CustomEvent('addressFinalized', { detail: window.foundLocationData }));
                } else {
                    // Anasayfaya yönlendir (Filtreleme için)
                    const params = new URLSearchParams({
                        neighborhood: window.foundLocationData.neighborhood || '',
                        district: window.foundLocationData.district || '',
                        province: window.foundLocationData.province || ''
                    });
                    window.location.href = '/?' + params.toString();
                }
            });
        }

        /////////////////////////////////////////////////////

        var wrapper = document.getElementById('login-modal-wrapper');
        var backdrop = document.getElementById('login-modal-backdrop');
        var box = document.getElementById('login-modal-box');
        var closeBtn = document.getElementById('login-modal-close');
        var openBtn = document.getElementById('header-login-button');

        // Elemanlar eksikse hata vermemesi için kontrol
        if (!wrapper || !openBtn) {
            console.error("Modal elemanları bulunamadı. ID'leri kontrol edin.");
            return;
        }

        function openModal() {
            // Scrollbar kaybolduğunda sayfanın kaymasını (layout shift) önlemek için padding ekle
            var scrollbarWidth = window.innerWidth - document.documentElement.clientWidth;
            document.body.style.paddingRight = scrollbarWidth + 'px';
            var navbar = document.getElementById('global-navbar');
            if (navbar) navbar.style.paddingRight = scrollbarWidth + 'px';

            wrapper.style.display = 'block';
            if (box) box.style.animation = 'loginModalIn 0.25s ease-out';
            document.body.style.overflow = 'hidden';
        }

        function closeModal() {
            function resetScrollbar() {
                document.body.style.overflow = '';
                document.body.style.paddingRight = '';
                var navbar = document.getElementById('global-navbar');
                if (navbar) navbar.style.paddingRight = '';
            }

            if (box) {
                box.style.animation = 'loginModalOut 0.2s ease-in forwards';
                setTimeout(function () {
                    wrapper.style.display = 'none';
                    resetScrollbar();
                }, 200);
            } else {
                wrapper.style.display = 'none';
                resetScrollbar();
            }
        }

        openBtn.addEventListener('click', openModal);
        if (closeBtn) closeBtn.addEventListener('click', closeModal);
        if (backdrop) backdrop.addEventListener('click', closeModal);

        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && wrapper.style.display === 'block') {
                closeModal();
            }
        });

        var searchInput = document.getElementById('search-input-side-filters');

        if (searchInput) {
            searchInput.addEventListener('input', function () {
                var filter = searchInput.value.toLowerCase();
                // Index.cshtml içindeki menü öğelerini seçer
                var menuItems = document.querySelectorAll('.vendor-list-revamp li.vendor-tile-revamp');

                menuItems.forEach(function (item) {
                    var menuNameElement = item.querySelector('.vendor-name');
                    if (menuNameElement) {
                        var menuName = menuNameElement.textContent || menuNameElement.innerText;
                        // Yazılan metin menü isminde geçiyorsa göster, geçmiyorsa gizle
                        if (menuName.toLowerCase().indexOf(filter) > -1) {
                            item.style.display = "";
                        } else {
                            item.style.display = "none";
                        }
                    }
                });
            });
        }


        // --- NAVBAR SEPET MİNİMUM TUTAR KONTROLÜ ---
        window.updateNavbarCartCheck = function() {
            const savedCart = localStorage.getItem('shopping_cart');
            if (!savedCart) return;
            
            const cart = JSON.parse(savedCart);
            if (cart.length === 0) return;

            const minAmounts = JSON.parse(localStorage.getItem('min_basket_amounts') || '{}');
            
            // Sepetteki her restoran için ayrı ayrı toplam tutarı hesapla
            const restaurantTotals = {};
            cart.forEach(item => {
                if (!restaurantTotals[item.restaurantId]) {
                    restaurantTotals[item.restaurantId] = 0;
                }
                restaurantTotals[item.restaurantId] += (item.price * item.quantity);
            });
            
            
            // "Ödemeye Git" butonu HTML id'den bağımsız olarak metin ve linke göre bulunur
            const checkoutElements = Array.from(document.querySelectorAll('a, button')).filter(el => {
                const text = (el.innerText || '').toLowerCase().trim();
                const href = el.getAttribute('href') || '';
                // Sayfadaki ana sepet hariç diğer (Navbar vb) sepetlerdeki ödeme butonlarını bul
                return (text.includes('ödemeye git') || href.includes('Checkout') || el.id === 'btn-place-order') && !el.closest('#cart-summary');
            });

            checkoutElements.forEach(checkoutBtn => {
                // Butonun hangi restorana ait olduğunu href veya onclick içinden yakalayalım
                const href = checkoutBtn.getAttribute('href') || '';
                const onclick = checkoutBtn.getAttribute('onclick') || '';
                let btnRestId = checkoutBtn.getAttribute('data-restaurant-id');
                
                if (!btnRestId) {
                    const hrefMatch = href.match(/[?&]restaurantId=(\d+)/i) || href.match(/\/Checkout(?:Login)?\/(\d+)/i);
                    if (hrefMatch) btnRestId = hrefMatch[1];
                    else {
                        const onclickMatch = onclick.match(/proceedToCheckout\(['"]?(\d+)['"]?\)/i) || onclick.match(/Checkout(?:Login)?\(['"]?(\d+)['"]?\)/i);
                        if (onclickMatch) btnRestId = onclickMatch[1];
                        else if (checkoutBtn.id === 'btn-place-order') {
                            const urlMatch = window.location.href.match(/[?&]restaurantId=(\d+)/i) || window.location.href.match(/\/Checkout(?:Login)?\/(\d+)/i);
                            if (urlMatch) btnRestId = urlMatch[1];
                        }
                    }
                }

                let btnValid = true;
                let btnWarningMessages = [];

                if (btnRestId && restaurantTotals[btnRestId] !== undefined) {
                    const minAmount = minAmounts[btnRestId] || 0;
                    if (minAmount > 0 && restaurantTotals[btnRestId] < minAmount) {
                        btnValid = false;
                        const rName = cart.find(i => i.restaurantId == btnRestId)?.restaurantName || 'Restoran';
                        btnWarningMessages.push(`<b>${rName}</b> için en az ${minAmount.toLocaleString('tr-TR', {style: 'currency', currency: 'TRY'})}'lik ürün ekleyin.`);
                    }
                } else {
                    for (const rId in restaurantTotals) {
                        const minAmount = minAmounts[rId] || 0;
                        if (minAmount > 0 && restaurantTotals[rId] < minAmount) {
                            btnValid = false;
                            const rName = cart.find(i => i.restaurantId == rId)?.restaurantName || 'Restoran';
                            btnWarningMessages.push(`<b>${rName}</b> için en az ${minAmount.toLocaleString('tr-TR', {style: 'currency', currency: 'TRY'})}'lik ürün ekleyin.`);
                        }
                    }
                }

                if (!btnValid) {
                    // Butonu tıklnamaz hale getir (Linkler için pointer-events kritik)
                    checkoutBtn.classList.add('disabled');
                    checkoutBtn.style.opacity = "0.6";
                    checkoutBtn.style.pointerEvents = "none";
                    checkoutBtn.style.cursor = "not-allowed";
                    
                    if (checkoutBtn.id === 'btn-place-order') {
                        checkoutBtn.disabled = true;
                    }
                    
                    // Dinamik uyarı metni ekle (Html değiştirmeden)
                    let warningText = checkoutBtn.parentNode.querySelector('.navbar-min-basket-warning');
                    if (!warningText) {
                        warningText = document.createElement('div');
                        warningText.className = 'navbar-min-basket-warning text-danger small mt-2 text-center fw-bold';
                        checkoutBtn.parentNode.insertBefore(warningText, checkoutBtn.nextSibling);
                    }
                    // Tüm hatalı restoranların uyarılarını alt alta birleştir
                    warningText.innerHTML = btnWarningMessages.join('<br>');
                    warningText.style.display = 'block';
                } else {
                    checkoutBtn.classList.remove('disabled');
                    checkoutBtn.style.opacity = "1";
                    checkoutBtn.style.pointerEvents = "auto";
                    checkoutBtn.style.cursor = "pointer";
                    
                    if (checkoutBtn.id === 'btn-place-order' && checkoutBtn.disabled) {
                        checkoutBtn.disabled = false;
                        const nameInput = document.getElementById('name');
                        if (nameInput) nameInput.dispatchEvent(new Event('input'));
                    }
                    
                    let warningText = checkoutBtn.parentNode.querySelector('.navbar-min-basket-warning');
                    if (warningText) {
                        warningText.style.display = 'none';
                    }
                }
            });
        };

        // Orijinal global güncellemeyi (updateGlobalCartUI) kes ve bizim navbar kontrolünü arkasına ekle.
        if (typeof window.updateGlobalCartUI === 'function' && !window.updateGlobalCartUI.hasNavbarCheck) {
            const originalUpdateGlobal = window.updateGlobalCartUI;
            window.updateGlobalCartUI = function() {
                originalUpdateGlobal();
                setTimeout(window.updateNavbarCartCheck, 100);
            };
            window.updateGlobalCartUI.hasNavbarCheck = true;
        }

        // Açılır menü vb. yapılar için arka planda düzenli olarak buton kontrolü yap
        setTimeout(window.updateNavbarCartCheck, 500);
        setInterval(window.updateNavbarCartCheck, 1500);

        // EKSTRA GÜVENLİK: Ödemeye Git linklerine/butonlarına tıklamayı anında yakala ve engelle
        document.addEventListener('click', function(e) {
            const checkoutBtn = e.target.closest('a[href*="Checkout"], button');
            if (checkoutBtn && (checkoutBtn.innerText.toLowerCase().includes('ödemeye git') || (checkoutBtn.getAttribute('href') && checkoutBtn.getAttribute('href').includes('Checkout')) || checkoutBtn.id === 'btn-place-order')) {
                const savedCart = localStorage.getItem('shopping_cart');
                if (savedCart) {
                    const cart = JSON.parse(savedCart);
                    if (cart.length > 0) {
                        const minAmounts = JSON.parse(localStorage.getItem('min_basket_amounts') || '{}');
                        
                        const restaurantTotals = {};
                        cart.forEach(item => {
                            if (!restaurantTotals[item.restaurantId]) {
                                restaurantTotals[item.restaurantId] = 0;
                            }
                            restaurantTotals[item.restaurantId] += (item.price * item.quantity);
                        });
                        
                        const href = checkoutBtn.getAttribute('href') || '';
                        const onclick = checkoutBtn.getAttribute('onclick') || '';
                        let btnRestId = checkoutBtn.getAttribute('data-restaurant-id');
                        
                        if (!btnRestId) {
                            const hrefMatch = href.match(/[?&]restaurantId=(\d+)/i) || href.match(/\/Checkout(?:Login)?\/(\d+)/i);
                            if (hrefMatch) btnRestId = hrefMatch[1];
                            else {
                                const onclickMatch = onclick.match(/proceedToCheckout\(['"]?(\d+)['"]?\)/i) || onclick.match(/Checkout(?:Login)?\(['"]?(\d+)['"]?\)/i);
                                if (onclickMatch) btnRestId = onclickMatch[1];
                                else if (checkoutBtn.id === 'btn-place-order') {
                                    const urlMatch = window.location.href.match(/[?&]restaurantId=(\d+)/i) || window.location.href.match(/\/Checkout(?:Login)?\/(\d+)/i);
                                    if (urlMatch) btnRestId = urlMatch[1];
                                }
                            }
                        }
                        
                        if (btnRestId && restaurantTotals[btnRestId] !== undefined) {
                            const minAmount = minAmounts[btnRestId] || 0;
                            if (minAmount > 0 && restaurantTotals[btnRestId] < minAmount) {
                                e.preventDefault();
                                e.stopPropagation();
                            }
                        } else {
                            for (const rId in restaurantTotals) {
                                const minAmount = minAmounts[rId] || 0;
                                if (minAmount > 0 && restaurantTotals[rId] < minAmount) {
                                    e.preventDefault();
                                    e.stopPropagation();
                                    break;
                                }
                            }
                        }
                    }
                }
            }
        }, true); // true = Capturing phase (En erken aşamada yakalar)

    });
})();