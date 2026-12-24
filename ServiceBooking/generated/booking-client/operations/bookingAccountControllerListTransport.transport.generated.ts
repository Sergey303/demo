import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingAccountControllerListTransport.metadata.generated.json";
import type { ListBookingAccountRequest } from "../bookingaccounts/types/ListBookingAccountRequest.generated";import type { ListBookingAccountResult } from "../bookingaccounts/types/ListBookingAccountResult.generated";
export const bookingAccountControllerListTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingAccountControllerListTransport = defineEndpointTransport<{ request: ListBookingAccountRequest; }, ListBookingAccountResult>(bookingAccountControllerListTransportMetadata);
