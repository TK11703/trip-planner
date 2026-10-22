ALTER TABLE users
    ADD COLUMN default_currency_code text NOT NULL DEFAULT 'USD';

ALTER TABLE trips
    ADD COLUMN currency_code text NOT NULL DEFAULT 'USD';

ALTER TABLE parsed_item_drafts
    ADD COLUMN estimated_cost_currency_code text NULL;

UPDATE parsed_item_drafts
SET estimated_cost_currency_code = 'USD'
WHERE estimated_cost IS NOT NULL;
