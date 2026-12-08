export class Address {
    id = '';
    country = '';
    street = '';
    city = '';
    state = '';
    postalCode = '';

    set zip(value: string) {
        this.postalCode = value;
    }

    get zip(): string {
        return this.postalCode;
    }

    jsonify() {
        return {
            country: this.country,
            street: this.street,
            city: this.city,
            state: this.state,
            postalCode: this.postalCode
        };
    }
}
