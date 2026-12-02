CREATE SCHEMA transactions;

CREATE TABLE transactions.orders
(
    login varchar(5) NOT NULL,
    item integer NOT NULL,
    pieces integer NOT NULL,
    otime DATE DEFAULT(NOW()) NOT NULL
)

TRUNCATE TABLE  transactions.orders;

INSERT INTO transactions.orders (login, item, pieces)
VALUES 
('abc01',1,100),
('abc02',2,200),
('abc03',3,300),
('abc04',4,400),
('abc05',5,500);

INSERT INTO transactions.orders (login, item, pieces)
SELECT login, item, pieces
FROM transactions.orders
WHERE item < 5;




